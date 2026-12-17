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
 def do_GET(self):
  if self.path=='/crl':
   self.send_response(200);self.send_header('Content-type','application/pkix-crl');self.end_headers();self.wfile.write(crl);return
  conn=http.client.HTTPConnection('127.0.0.1',port,timeout=5)
  conn.request(self.command,self.path,headers={'Host':self.headers['Host'],'X-Forwarded-Proto':'https'})
  r=conn.getresponse();data=r.read()
  self.send_response(r.status);self.send_header('Content-Length',str(len(data)));self.end_headers();self.wfile.write(data);conn.close()
 do_POST=do_GET
 def log_message(self,*a):pass
def serve(server):threading.Thread(target=server.serve_forever,daemon=True).start()
def name(s):return x509.Name([x509.NameAttribute(NameOID.COMMON_NAME,s)])
def keygen():return rsa.generate_private_key(public_exponent=65537,key_size=2048)
now=datetime.now(timezone.utc);day=timedelta(days=1)
with tempfile.TemporaryDirectory() as folder:
 d=Path(folder);pem=ser.Encoding.PEM
 caKey=keygen();key=keygen()
 cn=name('KromaRec temporary CA '+secrets.token_hex(5))
 def builder(subject,k,end):
  return x509.CertificateBuilder().subject_name(subject).issuer_name(cn).serial_number(x509.random_serial_number()).public_key(k.public_key()).not_valid_before(now-day*2).not_valid_after(end)
 ca=builder(cn,caKey,now+day*2).add_extension(x509.BasicConstraints(ca=True,path_length=0),True).sign(caKey,hashes.SHA256())
 (d/'ca').write_bytes(ca.public_bytes(pem))
 (d/'key').write_bytes(key.private_bytes(pem,ser.PrivateFormat.PKCS8,ser.NoEncryption()))
 rev=http.server.ThreadingHTTPServer(('127.0.0.1',0),Proxy);serve(rev)
 point=x509.DistributionPoint([x509.UniformResourceIdentifier(f'http://127.0.0.1:{rev.server_port}/crl')],None,None,None)
 def leaf(host,days=1,cdp=True):
  b=builder(name(host),key,now+day*days).add_extension(x509.BasicConstraints(ca=False,path_length=None),True).add_extension(x509.SubjectAlternativeName([x509.DNSName(host)]),False).add_extension(x509.ExtendedKeyUsage([ExtendedKeyUsageOID.SERVER_AUTH]),False)
  if cdp:b=b.add_extension(x509.CRLDistributionPoints([point]),False)
  return b.sign(caKey,hashes.SHA256())
 good=leaf('*.rec.test');bad=leaf('*.other.test');expired=leaf('*.rec.test',-1);revoked=leaf('*.rec.test');offline=leaf('*.rec.test',cdp=False)
 item=x509.RevokedCertificateBuilder().serial_number(revoked.serial_number).revocation_date(now-day).build()
 crl=x509.CertificateRevocationListBuilder().issuer_name(cn).last_update(now-day).next_update(now+day).add_revoked_certificate(item).sign(caKey,hashes.SHA256()).public_bytes(ser.Encoding.DER)
 for tls,profile in [(False,'minimal'),(False,'recflare'),(True,'minimal'),(True,'recflare')]:
  with socket.socket() as sock:
   sock.bind(('127.0.0.1',0));port=sock.getsockname()[1] if tls else 8080
  public=8443 if tls else port
  env=dict(os.environ,KROMAREC_DB=str(d/'test.db'),KROMAREC_ASSETS=str(root/'assets'),KROMAREC_NETWORK_MODE='https-proxy' if tls else 'local-http',KROMAREC_BIND=f'127.0.0.1:{port}',KROMAREC_DOMAIN='rec.test',KROMAREC_DISCOVERY_PROFILE=profile,KROMAREC_JWT_SECRET=secrets.token_hex(32))
  if tls:env['KROMAREC_HTTPS_PORT']=str(public)
  proc=sp.Popen([root/'bin/kromarec'],cwd=d,env=env,stdout=sp.DEVNULL)
  try:
   for _ in range(100):
    try:socket.create_connection(('127.0.0.1',port),timeout=.2).close();break
    except OSError:time.sleep(.03)
   cfg=d/'app.cfg';cfg.write_text((patch/'config'/('https.cfg' if tls else 'local-http.cfg')).read_text().replace('ns.rec.test:8080','ns.rec.test').replace('ns.rec.test',f'ns.rec.test:{public}'))
   cmd=app+[str(cfg),'--loopback']
   if not tls:sp.run(cmd,check=True);continue
   cases=[(good,'PASS startup')]
   if profile=='minimal':cases+=[(bad,'RemoteCertificateNameMismatch'),(expired,'NotTimeValid'),(revoked,'Revoked'),(good,'UntrustedRoot'),(offline,'RevocationStatusUnknown')]
   for cert,expect in cases:
    (d/'cert').write_bytes(cert.public_bytes(pem)+ca.public_bytes(pem))
    proxy=http.server.ThreadingHTTPServer(('127.0.0.1',public),Proxy)
    ctx=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER);ctx.load_cert_chain(d/'cert',d/'key');proxy.socket=ctx.wrap_socket(proxy.socket,server_side=True);serve(proxy)
    try:
     clientenv=dict(os.environ,SSL_CERT_FILE=str(d/'ca'),HOME=str(d/secrets.token_hex(5)),DOTNET_CLI_TELEMETRY_OPTOUT='1',NO_PROXY='127.0.0.1,localhost')
     if expect=='UntrustedRoot':del clientenv['SSL_CERT_FILE']
     result=sp.run(cmd,capture_output=True,text=True,env=clientenv,timeout=60)
     print(expect, result.returncode, result.stdout, result.stderr,flush=True)
     assert (result.returncode==0)==(expect=='PASS startup') and expect in result.stdout,expect
    finally:proxy.shutdown();proxy.server_close()
  finally:proc.terminate();proc.wait()
 rev.shutdown();rev.server_close()
