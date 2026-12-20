using System;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

// Used exclusively by the standalone preflight. The game has its own trust stack.
internal static class TlsReport
{
    internal static bool Validate(X509Certificate certificate, X509Chain chain, SslPolicyErrors errors, string expectedRoot)
    {
        Console.WriteLine($"TLS OS policy={errors} revocation=Online");
        if (certificate == null || chain == null || chain.ChainElements.Count == 0) return false;
        using var leaf = new X509Certificate2(certificate);
        var now = DateTime.UtcNow;
        bool valid = now >= leaf.NotBefore.ToUniversalTime() && now <= leaf.NotAfter.ToUniversalTime();
        bool san = leaf.Extensions["2.5.29.17"] != null;
        Console.WriteLine($"Leaf SHA256={leaf.GetCertHashString(HashAlgorithmName.SHA256)} SAN={san} timeValid={valid}");
        Console.WriteLine($"Validity UTC {leaf.NotBefore.ToUniversalTime():O} to {leaf.NotAfter.ToUniversalTime():O}");
        Console.WriteLine($"Chain length={chain.ChainElements.Count} CRL-distribution={leaf.Extensions["2.5.29.31"] != null} AIA={leaf.Extensions["1.3.6.1.5.5.7.1.1"] != null}");
        for (int i=0; i<chain.ChainElements.Count; i++)
            foreach (var status in chain.ChainElements[i].ChainElementStatus)
                Console.WriteLine($"Chain element {i} status={status.Status}");
        foreach (var status in chain.ChainStatus)
            if (status.Status != X509ChainStatusFlags.NoError) return false;
        Console.WriteLine($"Signature={leaf.SignatureAlgorithm.Value} key={leaf.PublicKey.Oid.Value} keyUsage={leaf.Extensions["2.5.29.15"] != null} EKU={leaf.Extensions["2.5.29.37"] != null}");
        if (expectedRoot != null)
        {
            var root = chain.ChainElements[chain.ChainElements.Count - 1].Certificate;
            bool match = chain.ChainElements.Count > 1 &&
                expectedRoot.Equals(root.GetCertHashString(HashAlgorithmName.SHA256), StringComparison.OrdinalIgnoreCase);
            Console.WriteLine($"Expected root match={match}");
            if (!match) return false;
        }
        return errors == SslPolicyErrors.None && valid && san;
    }
}
