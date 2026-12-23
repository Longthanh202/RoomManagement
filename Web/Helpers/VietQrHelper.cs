using System;
using System.Security.Cryptography;
using System.Text;

namespace Web.Helpers
{
    public static class VietQrHelper
    {
        public static string BuildQrUrl(
            string bankCode,
            string accountNumber,
            string accountName,
            decimal amount,
            string transferContent)
        {
            if (amount <= 0 ||
                string.IsNullOrWhiteSpace(bankCode) ||
                string.IsNullOrWhiteSpace(accountNumber) ||
                string.IsNullOrWhiteSpace(accountName) ||
                string.IsNullOrWhiteSpace(transferContent))
            {
                return null;
            }

            long roundedAmount = decimal.ToInt64(decimal.Round(amount, 0));
            if (roundedAmount <= 0)
            {
                return null;
            }

            return "https://img.vietqr.io/image/" +
                Uri.EscapeDataString(bankCode.Trim()) + "-" +
                Uri.EscapeDataString(accountNumber.Trim()) +
                "-compact2.png?amount=" + roundedAmount +
                "&addInfo=" + Uri.EscapeDataString(transferContent.Trim()) +
                "&accountName=" + Uri.EscapeDataString(accountName.Trim());
        }

        public static string ComputeSha256Hex(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return null;
            }

            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
                var sb = new StringBuilder(bytes.Length * 2);
                foreach (var b in bytes)
                {
                    sb.Append(b.ToString("X2"));
                }

                return sb.ToString();
            }
        }

        public static bool VerifyApiKeyHash(string providedKey, string expectedHexHash)
        {
            if (string.IsNullOrWhiteSpace(providedKey) ||
                string.IsNullOrWhiteSpace(expectedHexHash))
            {
                return false;
            }

            string actualHex = ComputeSha256Hex(providedKey.Trim());
            string expected = expectedHexHash.Trim().ToUpperInvariant();
            if (actualHex == null || actualHex.Length != expected.Length)
            {
                return false;
            }

            int diff = 0;
            for (int i = 0; i < actualHex.Length; i++)
            {
                diff |= actualHex[i] ^ expected[i];
            }

            return diff == 0;
        }
    }
}
