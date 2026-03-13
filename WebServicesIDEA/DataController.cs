using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.AspNetCore.Http;

using System;
using System.Data;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.Runtime.Versioning;
using System.Security.Claims;
using System.Text;


namespace WebServicesIDEA
{
    public class DataController
    {
        private const string tenantId = "239d5f0a-3c77-4ff3-8641-28759e72950f";
        private const string clientId = "4cb290c0-5305-4551-9759-ea0657cd60e9";
        private const string clientSecret = "DAP8Q~M1ykdaD1.Z4JiZqYw-BOKqWA6CSZv0mds.";

        public string CadenaSql()
        {
            var vaultUri = new Uri("https://kv-ideaclientes.vault.azure.net/");


            var credential = new ClientSecretCredential(
                tenantId,
                clientId,
                clientSecret
            );

            var client = new SecretClient(vaultUri, credential);

            var secretSql = client.GetSecret("CadenaConexionBDSQL");

            return secretSql.Value.Value;
        }

        public string CadenaAS400()
        {
            var vaultUri = new Uri("https://kv-ideaclientes.vault.azure.net/");


            var credential = new ClientSecretCredential(
                tenantId,
                clientId,
                clientSecret
            );

            var client = new SecretClient(vaultUri, credential);

            var secretAs400 = client.GetSecret("CadenaConexionBDAS400");

            return secretAs400.Value.Value;
        }

        public string CadenaSQLPru()
        {
            var vaultUri = new Uri("https://kv-ideaclientes.vault.azure.net/");


            var credential = new ClientSecretCredential(
                tenantId,
                clientId,
                clientSecret
            );

            var client = new SecretClient(vaultUri, credential);

            var secretSqlPru = client.GetSecret("CadenaConexionDBSQLPRU");

            return secretSqlPru.Value.Value;
        }

    }
}
