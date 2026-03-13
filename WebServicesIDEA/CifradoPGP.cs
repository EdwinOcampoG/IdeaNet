using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using Org.BouncyCastle.Bcpg;
using Org.BouncyCastle.Bcpg.OpenPgp;
using Org.BouncyCastle.Security;


namespace WebServicesIDEA
{
    public class CifradoPGP
    {
        public static void EncryptFile(
     string inputFilePath,
     string outputFilePath,
     string publicKeyPath,
     string privateKeyPath,
     string passphrase)
        {
            using (Stream publicKeyStream = File.OpenRead(publicKeyPath))
            using (Stream privateKeyStream = File.OpenRead(privateKeyPath))
            using (Stream outputStream = File.Create(outputFilePath))
            using (Stream inputFileStream = File.OpenRead(inputFilePath))
            {
                PgpPublicKey publicKey = ReadPublicKey(publicKeyStream);
                PgpSecretKey secretKey = ReadSecretKey(privateKeyStream);
                PgpPrivateKey privateKey = secretKey.ExtractPrivateKey(passphrase.ToCharArray());

                EncryptAndSign(inputFileStream, outputStream, publicKey, privateKey, secretKey);
            }
        }

        private static void EncryptAndSign(
            Stream inputFileStream,
            Stream outputStream,
            PgpPublicKey publicKey,
            PgpPrivateKey privateKey,
            PgpSecretKey secretKey)
        {
            using (MemoryStream bOut = new MemoryStream())
            {
                PgpCompressedDataGenerator compressedData = new PgpCompressedDataGenerator(CompressionAlgorithmTag.Zip);
                Stream compressedStream = compressedData.Open(bOut);

                PgpLiteralDataGenerator literalData = new PgpLiteralDataGenerator();
                Stream literalStream = literalData.Open(compressedStream, PgpLiteralData.Binary, "file", inputFileStream.Length, DateTime.UtcNow);
                inputFileStream.CopyTo(literalStream);

                literalStream.Close();
                compressedStream.Close();
                //compressedData.Close();

                PgpSignatureGenerator signatureGenerator = new PgpSignatureGenerator(secretKey.PublicKey.Algorithm, HashAlgorithmTag.Sha256);
                signatureGenerator.InitSign(PgpSignature.BinaryDocument, privateKey);

                PgpEncryptedDataGenerator encryptedDataGenerator = new PgpEncryptedDataGenerator(SymmetricKeyAlgorithmTag.Aes256, true, new SecureRandom());
                encryptedDataGenerator.AddMethod(publicKey);

                Stream encryptedOut = encryptedDataGenerator.Open(outputStream, bOut.Length);
                bOut.WriteTo(encryptedOut);
                encryptedOut.Close();
            }
        }

        private static PgpPublicKey ReadPublicKey(Stream publicKeyStream)
        {
            PgpPublicKeyRingBundle keyRingBundle = new PgpPublicKeyRingBundle(PgpUtilities.GetDecoderStream(publicKeyStream));

            foreach (PgpPublicKeyRing keyRing in keyRingBundle.GetKeyRings())
            {
                foreach (PgpPublicKey key in keyRing.GetPublicKeys())
                {
                    if (key.IsEncryptionKey)
                        return key;
                }
            }
            throw new ArgumentException("No se encontró una clave pública válida.");
        }

        private static PgpSecretKey ReadSecretKey(Stream privateKeyStream)
        {
            PgpSecretKeyRingBundle keyRingBundle = new PgpSecretKeyRingBundle(PgpUtilities.GetDecoderStream(privateKeyStream));

            foreach (PgpSecretKeyRing keyRing in keyRingBundle.GetKeyRings())
            {
                foreach (PgpSecretKey key in keyRing.GetSecretKeys())
                {
                    if (key.IsSigningKey)
                        return key;
                }
            }
            throw new ArgumentException("No se encontró una clave secreta válida.");
        }
    }
}