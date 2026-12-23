using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Web;

namespace Web.Helpers
{
    public static class PaymentProofStorage
    {
        public const int MaximumFileLength = 2 * 1024 * 1024;
        private const string PaymentProofMarker = "PAYMENT_PROOF:";

        public static bool TrySave(
            HttpPostedFileBase file,
            string directory,
            out string fileName,
            out string errorCode)
        {
            fileName = null;
            errorCode = null;
            if (file == null || file.ContentLength <= 0)
            {
                errorCode = MessageCodes.PaymentProofRequired;
                return false;
            }

            if (file.ContentLength > MaximumFileLength)
            {
                errorCode = MessageCodes.PaymentProofTooLarge;
                return false;
            }

            using (var contents = new MemoryStream())
            {
                var buffer = new byte[8192];
                var input = file.InputStream;
                int count;
                while ((count = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if (contents.Length + count > MaximumFileLength)
                    {
                        errorCode = MessageCodes.PaymentProofTooLarge;
                        return false;
                    }

                    contents.Write(buffer, 0, count);
                }

                if (contents.Length == 0)
                {
                    errorCode = MessageCodes.PaymentProofRequired;
                    return false;
                }

                string extension;
                try
                {
                    contents.Position = 0;
                    using (var image = Image.FromStream(contents, false, true))
                    {
                        if ((long)image.Width * image.Height > 40000000L ||
                            image.Width > 8000 ||
                            image.Height > 8000)
                        {
                            errorCode = MessageCodes.InvalidPaymentProof;
                            return false;
                        }

                        if (image.RawFormat.Guid == ImageFormat.Jpeg.Guid)
                        {
                            extension = ".jpg";
                        }
                        else if (image.RawFormat.Guid == ImageFormat.Png.Guid)
                        {
                            extension = ".png";
                        }
                        else
                        {
                            errorCode = MessageCodes.InvalidPaymentProof;
                            return false;
                        }
                    }
                }
                catch (ArgumentException)
                {
                    errorCode = MessageCodes.InvalidPaymentProof;
                    return false;
                }
                catch (ExternalException)
                {
                    errorCode = MessageCodes.InvalidPaymentProof;
                    return false;
                }
                catch (OutOfMemoryException)
                {
                    errorCode = MessageCodes.InvalidPaymentProof;
                    return false;
                }

                Directory.CreateDirectory(directory);
                fileName = Guid.NewGuid().ToString("N") + extension;
                var path = Path.Combine(directory, fileName);
                contents.Position = 0;
                using (var output = new FileStream(
                    path,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None))
                {
                    contents.CopyTo(output);
                }
            }

            return true;
        }

        public static string BuildPaymentNote(string fileName)
        {
            return IsValidFileName(fileName)
                ? PaymentProofMarker + fileName
                : null;
        }

        public static bool TryGetFileName(string paymentNote, out string fileName)
        {
            fileName = null;
            if (string.IsNullOrEmpty(paymentNote) ||
                !paymentNote.StartsWith(PaymentProofMarker, StringComparison.Ordinal))
            {
                return false;
            }

            var candidate = paymentNote.Substring(PaymentProofMarker.Length);
            if (!IsValidFileName(candidate))
            {
                return false;
            }

            fileName = candidate;
            return true;
        }

        public static bool IsValidFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName) ||
                Path.GetFileName(fileName) != fileName)
            {
                return false;
            }

            var extension = Path.GetExtension(fileName);
            if (extension != ".jpg" && extension != ".png")
            {
                return false;
            }

            Guid parsed;
            return Guid.TryParseExact(
                Path.GetFileNameWithoutExtension(fileName),
                "N",
                out parsed);
        }

        public static string GetContentType(string fileName)
        {
            if (!IsValidFileName(fileName))
            {
                return null;
            }

            return Path.GetExtension(fileName) == ".png"
                ? "image/png"
                : "image/jpeg";
        }
    }
}
