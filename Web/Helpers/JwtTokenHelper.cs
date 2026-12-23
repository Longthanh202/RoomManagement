using Newtonsoft.Json;
using System;
using System.Configuration;
using System.Security.Cryptography;
using System.Text;

namespace Web.Helpers
{
    public class JwtTokenPayload
    {
        [JsonProperty("sub")]
        public long AccountId { get; set; }

        [JsonProperty("username")]
        public string Username { get; set; }

        [JsonProperty("role")]
        public string Role { get; set; }

        [JsonProperty("pwdChange")]
        public bool RequiresPasswordChange { get; set; }

        [JsonProperty("iat")]
        public long IssuedAt { get; set; }

        [JsonProperty("exp")]
        public long ExpiresAt { get; set; }
    }

    public static class JwtTokenHelper
    {
        private static readonly byte[] FallbackSecret = GenerateEphemeralSecret();
        private static readonly DateTime UnixEpoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static int GetDefaultExpireMinutes()
        {
            int minutes;
            if (int.TryParse(ConfigurationManager.AppSettings["JwtExpireMinutes"], out minutes) &&
                minutes >= 15 && minutes <= 43200)
            {
                return minutes;
            }

            return 10080; // 7 ngày
        }

        public static string CreateToken(
            long accountId,
            string username,
            string role,
            bool requiresPasswordChange,
            int? expireMinutes = null)
        {
            var now = DateTime.UtcNow;
            var exp = now.AddMinutes(expireMinutes ?? GetDefaultExpireMinutes());

            var headerJson = JsonConvert.SerializeObject(new
            {
                alg = "HS256",
                typ = "JWT"
            });

            var payload = new JwtTokenPayload
            {
                AccountId = accountId,
                Username = username,
                Role = role,
                RequiresPasswordChange = requiresPasswordChange,
                IssuedAt = ToUnixTimeSeconds(now),
                ExpiresAt = ToUnixTimeSeconds(exp)
            };
            var payloadJson = JsonConvert.SerializeObject(payload);

            string encodedHeader = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
            string encodedPayload = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
            string unsignedToken = encodedHeader + "." + encodedPayload;
            string signature = ComputeSignature(unsignedToken);

            return unsignedToken + "." + signature;
        }

        public static JwtTokenPayload ValidateToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            string[] parts = token.Trim().Split('.');
            if (parts.Length != 3)
            {
                return null;
            }

            string unsignedToken = parts[0] + "." + parts[1];
            string expectedSignature = ComputeSignature(unsignedToken);
            if (!FixedTimeEquals(parts[2], expectedSignature))
            {
                return null;
            }

            try
            {
                string payloadJson = Encoding.UTF8.GetString(Base64UrlDecode(parts[1]));
                var payload = JsonConvert.DeserializeObject<JwtTokenPayload>(payloadJson);
                if (payload == null ||
                    string.IsNullOrWhiteSpace(payload.Username) ||
                    string.IsNullOrWhiteSpace(payload.Role))
                {
                    return null;
                }

                long nowUnix = ToUnixTimeSeconds(DateTime.UtcNow);
                if (payload.ExpiresAt <= nowUnix)
                {
                    return null;
                }

                return payload;
            }
            catch
            {
                return null;
            }
        }

        private static string ComputeSignature(string unsignedToken)
        {
            using (var hmac = new HMACSHA256(GetSecretBytes()))
            {
                var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(unsignedToken));
                return Base64UrlEncode(hash);
            }
        }

        private static byte[] GetSecretBytes()
        {
            string envSecret = Environment.GetEnvironmentVariable("ROOMCARE_JWT_SECRET");
            if (!string.IsNullOrWhiteSpace(envSecret))
            {
                return Encoding.UTF8.GetBytes(envSecret.Trim());
            }

            string configSecret = ConfigurationManager.AppSettings["JwtSecretKey"];
            if (!string.IsNullOrWhiteSpace(configSecret))
            {
                return Encoding.UTF8.GetBytes(configSecret.Trim());
            }

            return FallbackSecret;
        }

        private static byte[] GenerateEphemeralSecret()
        {
            var bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }

            return bytes;
        }

        private static long ToUnixTimeSeconds(DateTime utcTime)
        {
            return (long)(utcTime - UnixEpoch).TotalSeconds;
        }

        private static string Base64UrlEncode(byte[] input)
        {
            return Convert.ToBase64String(input)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }

        private static byte[] Base64UrlDecode(string input)
        {
            string output = input
                .Replace('-', '+')
                .Replace('_', '/');
            switch (output.Length % 4)
            {
                case 2: output += "=="; break;
                case 3: output += "="; break;
            }

            return Convert.FromBase64String(output);
        }

        private static bool FixedTimeEquals(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length)
            {
                return false;
            }

            int diff = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }

            return diff == 0;
        }
    }
}
