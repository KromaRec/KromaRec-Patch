# Optional Linux integration test. Requires Python cryptography and the 0.10.9 package.
# All keys are temporary. SSL_CERT_FILE is scoped to the child process.
import os,tempfile,subprocess as sp,socket,time,ssl,threading,secrets,http.server,http.client,sys
from pathlib import Path
from datetime import datetime,timezone,timedelta
from cryptography import x509
from cryptography.hazmat.primitives import serialization as ser,hashes
from cryptography.hazmat.primitives.asymmetric import rsa
from cryptography.x509.oid import NameOID,ExtendedKeyUsageOID
root=Path(sys.argv[1]).resolve();patch=Path(sys.argv[2]).resolve()
app=['dotnet',str(patch/'tests/bin/Debug/net6.0/Checks.dll')]
class Proxy(http.server.BaseHTTPRequestHandler):
 def handle(self):
  try:super().handle()
  except (BrokenPipeError,ConnectionResetError):
   if not isinstance(self.connection,ssl.SSLSocket):raise
 def do_GET(self):
  if self.path=='/crl':
   self.send_response(200);self.send_header('Content-type','application/pkix-crl');self.end_headers();self.wfile.write(crl);return
  self.server.requests+=1
  conn=http.client.HTTPConnection('127.0.0.1',port,timeout=5)
  conn.request(self.command,self.path,headers={'Host':self.headers['Host'],'X-Forwarded-Proto':'https'})
  r=conn.getresponse();data=r.read()
  self.send_response(r.status);self.send_header('Content-Length',str(len(data)));self.end_headers();self.wfile.write(data);conn.close()
 do_POST=do_GET
 def log_message(self,*a):pass
def serve(server):threading.Thread(target=server.serve_forever,daemon=True).start()
def name(s):return x509.Name([x509.NameAttribute(NameOID.COMMON_NAME,s)])
def keygen():return rsa.generate_private_key(public_exponent=65537,key_size=3072)
now=datetime.now(timezone.utc);day=timedelta(days=1)
with tempfile.TemporaryDirectory() as folder:
 d=Path(folder);pem=ser.Encoding.PEM
 caKey=keygen();key=keygen()
 cn=name('KromaRec temporary CA '+secrets.token_hex(5))
 def builder(subject,k,end):
  return x509.CertificateBuilder().subject_name(subject).issuer_name(cn).serial_number(x509.random_serial_number()).public_key(k.public_key()).not_valid_before(now-day*2).not_valid_after(end)
 ca=builder(cn,caKey,now+day*3650).add_extension(x509.BasicConstraints(ca=True,path_length=0),True).sign(caKey,hashes.SHA256())
 (d/'ca').write_bytes(ca.public_bytes(pem))
 (d/'key').write_bytes(key.private_bytes(pem,ser.PrivateFormat.PKCS8,ser.NoEncryption()))
 rev=http.server.ThreadingHTTPServer(('127.0.0.1',0),Proxy);serve(rev)
 point=x509.DistributionPoint([x509.UniformResourceIdentifier(f'http://127.0.0.1:{rev.server_port}/crl')],None,None,None)
 def leaf(host,days=365,cdp=point):
  b=builder(name(host),key,now+day*days).add_extension(x509.BasicConstraints(ca=False,path_length=None),True).add_extension(x509.SubjectAlternativeName([x509.DNSName(host),x509.DNSName(host[2:])]),False).add_extension(x509.ExtendedKeyUsage([ExtendedKeyUsageOID.SERVER_AUTH]),False)
  b=b.add_extension(x509.KeyUsage(True,False,True,False,False,False,False,False,False),True)
  if cdp:b=b.add_extension(x509.CRLDistributionPoints([cdp]),False)
  return b.sign(caKey,hashes.SHA256())
 dead=socket.socket()
 dead.bind(('127.0.0.1',0)) # Reserved but not listening
 unavailable=x509.DistributionPoint([x509.UniformResourceIdentifier(f'http://127.0.0.1:{dead.getsockname()[1]}/crl')],None,None,None)
 unreachable=leaf('*.rec.test',cdp=unavailable)
 rootHash=ca.fingerprint(hashes.SHA256()).hex()
 good=leaf('*.rec.test');bad=leaf('*.other.test');expired=leaf('*.rec.test',-1);revoked=leaf('*.rec.test');offline=leaf('*.rec.test',cdp=False)
 item=x509.RevokedCertificateBuilder().serial_number(revoked.serial_number).revocation_date(now-day).build()
 crl=x509.CertificateRevocationListBuilder().issuer_name(cn).last_update(now-day).next_update(now+90*day).add_revoked_certificate(item).sign(caKey,hashes.SHA256()).public_bytes(ser.Encoding.DER)
 for tls,profile in [(False,'minimal'),(False,'recflare'),(True,'minimal'),(True,'recflare')]:
  with socket.socket() as sock:
   sock.bind(('127.0.0.1',0));port=sock.getsockname()[1] if tls else 8080
  public=8443 if tls else port
  env=dict({k:v for k,v in os.environ.items() if not k.startswith("KROMAREC_")},KROMAREC_DB=str(d/'test.db'),KROMAREC_ASSETS=str(root/'assets'),KROMAREC_NETWORK_MODE='https-proxy' if tls else 'local-http',KROMAREC_BIND=f'127.0.0.1:{port}',KROMAREC_DOMAIN='rec.test',KROMAREC_DISCOVERY_PROFILE=profile,KROMAREC_JWT_SECRET=secrets.token_hex(32))
  if tls:env['KROMAREC_HTTPS_PORT']=str(public)
  proc=sp.Popen([root/'bin/kromarec'],cwd=d,env=env,stdout=sp.DEVNULL)
  try:
   for _ in range(100):
    try:socket.create_connection(('127.0.0.1',port),timeout=.2).close();break
    except OSError:time.sleep(.03)
   cfg=d/'app.cfg';cfg.write_text((patch/'config'/('https.cfg' if tls else 'local-http.cfg')).read_text().replace('ns.rec.test:8080','ns.rec.test').replace('ns.rec.test',f'ns.rec.test:{public}'))
   cmd=app+[str(cfg),'--loopback']
   if not tls:sp.run(cmd,check=True);continue
   cases=[(good,'PASS startup'),(good,'Expected root match=False')]
   if profile=='recflare':cases.append((good,'PASS startup'))
   if profile=='minimal':cases+=[(unreachable,'RevocationStatusUnknown'),(bad,'RemoteCertificateNameMismatch'),(expired,'NotTimeValid'),(revoked,'Revoked'),(good,'UntrustedRoot'),(offline,'RevocationStatusUnknown')]
   for index,(cert,expect) in enumerate(cases):
    (d/'cert').write_bytes(cert.public_bytes(pem)+ca.public_bytes(pem))
    proxy=http.server.ThreadingHTTPServer(('127.0.0.1',public),Proxy)
    proxy.requests=0
    ctx=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER);ctx.load_cert_chain(d/'cert',d/'key');proxy.socket=ctx.wrap_socket(proxy.socket,server_side=True);serve(proxy)
    try:
     clientenv=dict(os.environ,SSL_CERT_FILE=str(d/'ca'),HOME=str(d/secrets.token_hex(5)),DOTNET_CLI_TELEMETRY_OPTOUT='1',NO_PROXY='127.0.0.1,localhost')
     if expect=='UntrustedRoot':del clientenv['SSL_CERT_FILE']
     expectedRoot="0"*64 if expect.startswith("Expected") else rootHash
     mode=['--tls12'] if profile=='recflare' and index==2 else []
     result=sp.run(cmd+mode+["--expected-root-sha256",expectedRoot],capture_output=True,text=True,env=clientenv,timeout=60)
     print(expect, result.returncode, result.stdout, result.stderr,flush=True)
     assert proxy.requests==(4 if expect=='PASS startup' else 0)
     assert (result.returncode==0)==(expect=='PASS startup') and expect in result.stdout,expect
    finally:proxy.shutdown();proxy.server_close()
   if profile=='recflare':
    # Send a genuine TLS 1.2 server flight with an invalid DER tag on the leaf.
    # Require the peer to return a fatal TLS alert before closing the socket.
    with socket.socket() as listener:
     listener.setsockopt(socket.SOL_SOCKET,socket.SO_REUSEADDR,1)
     listener.bind(('127.0.0.1',public));listener.listen();listener.settimeout(8)
     with sp.Popen(cmd+['--tls12'],env=clientenv,stdout=sp.PIPE,stderr=sp.PIPE) as client:
      conn,_=listener.accept()
      with conn:
       conn.settimeout(8)
       incoming,outgoing=ssl.MemoryBIO(),ssl.MemoryBIO()
       server=ctx.wrap_bio(incoming,outgoing,server_side=True)
       while not outgoing.pending:
        data=conn.recv(16384);assert data
        incoming.write(data)
        try:server.do_handshake()
        except ssl.SSLWantReadError:pass
       flight=bytearray(outgoing.read())
       offset=flight.index(good.public_bytes(ser.Encoding.DER))
       flight[offset]=0
       conn.sendall(flight)
       alert=conn.recv(7,socket.MSG_WAITALL)
       assert len(alert)==7 and alert[0]==21 and alert[5]==2,alert
      out,err=client.communicate(timeout=10)
      assert client.returncode==1 and b'PASS' not in out
      print('PASS malformed leaf rejected, TLS alert',alert[6])
    if os.getenv('CADDY_BIN'):
     # Standalone loopback Caddy with ephemeral files and no admin endpoint.
     caddy=Path(os.environ['CADDY_BIN']).resolve()
     lan=(patch/'config/Caddyfile.lan.example').read_text()
     lan=lan.replace('192.168.1.219','127.0.0.1').replace('127.0.0.1:8080',f'127.0.0.1:{port}')
     lan=lan.replace('rec.test, *.rec.test {',f'https://rec.test:{public}, https://*.rec.test:{public} {{')
     lan=lan.replace('/etc/caddy/kromarec/server.crt /etc/caddy/kromarec/server.key','cert key')
     lan=lan.replace('http://pki.rec.test',f'http://127.0.0.1:{rev.server_port}').replace('/kromarec.crl','/crl').replace('/srv/kromarec-public','web')
     rev.shutdown();rev.server_close()
     (d/'web').mkdir();(d/'web/crl').write_bytes(crl)
     (d/'cert').write_bytes(good.public_bytes(pem))
     (d/'Caddyfile').write_text('{\n admin off\n auto_https disable_redirects\n}\n'+lan)
     cenv=dict(os.environ,HOME=folder,XDG_DATA_HOME=folder,XDG_CONFIG_HOME=folder)
     sp.run([caddy,'validate','--config','Caddyfile'],env=cenv,cwd=d,check=True)
     server=sp.Popen([caddy,'run','--config','Caddyfile'],env=cenv,cwd=d)
     try:
      for _ in range(100):
       try:socket.create_connection(('127.0.0.1',public),timeout=.2).close();break
       except OSError:time.sleep(.03)
      assert server.poll() is None
      for mode in ([],['--tls12']):
       clientenv['HOME']=str(d/secrets.token_hex(5))
       sp.run(cmd+mode+['--expected-root-sha256',rootHash],env=clientenv,check=True,timeout=60)
      print('PASS Caddy recflare default and TLS 1.2')
     finally:server.terminate();server.wait(timeout=10)
  finally:proc.terminate();proc.wait()
 dead.close()
 rev.shutdown();rev.server_close()
