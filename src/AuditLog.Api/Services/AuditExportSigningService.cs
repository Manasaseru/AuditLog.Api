using AuditLog.Api.DTOs;
using AuditLog.Api.Interfaces;
using System.Security.Cryptography;
using System.Text.Json;

namespace AuditLog.Api.Services
{
    public class AuditExportSigningService : IAuditExportSigningService
    {
        private readonly string _privateKeyPath;
        private readonly IConfiguration _configuration;

        public string KeyId =>
        _configuration["AuditExportSigning:KeyId"]
            ?? throw new InvalidOperationException(
        "Audit export signing KeyId is not configured.");

        public AuditExportSigningService(IConfiguration configuration)
        {
            _privateKeyPath = configuration["AuditExportSigning:PrivateKeyPath"] ??
                throw new InvalidOperationException("Private Key Path is not configured");
            _configuration = configuration;
        }

        public string SignManifest(AuditExportManifest manifest)
        {
            string privateKeyPem = File.ReadAllText(_privateKeyPath);
            using RSA rsa = RSA.Create();
            rsa.ImportFromPem(privateKeyPem);

            byte[] manifestBytes = JsonSerializer.SerializeToUtf8Bytes(manifest);

            byte[] signature = rsa.SignData(manifestBytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);

            return Convert.ToBase64String(signature);
        }

        public bool VerifyManifest(AuditExportManifest manifest,string signatureBase64)
        {

            string configuredKeyId =_configuration["AuditExportSigning:KeyId"]
                                    ?? throw new InvalidOperationException("Audit export signing KeyId is not configured.");

            if (!string.Equals(
                    manifest.PublicKeyId,
                    configuredKeyId,
                    StringComparison.Ordinal))
            {
                return false;
            }
            string publicKeyPath =
                _configuration["AuditExportSigning:PublicKeyPath"]
                ?? throw new InvalidOperationException(
                    "Public key path is not configured.");

            string publicKeyPem = File.ReadAllText(publicKeyPath);

            using RSA rsa = RSA.Create();

            rsa.ImportFromPem(publicKeyPem);

            byte[] manifestBytes =
                JsonSerializer.SerializeToUtf8Bytes(manifest);

            byte[] signatureBytes =
                Convert.FromBase64String(signatureBase64);

            return rsa.VerifyData(
                manifestBytes,
                signatureBytes,
                HashAlgorithmName.SHA256,
                RSASignaturePadding.Pss);
        }
    }
}
