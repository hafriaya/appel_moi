using QRCoder;
using GestionContacts.Models;

namespace GestionContacts.Services;

public class QrCodeService
{
    /// <summary>
    /// Generates a QR code containing vCard data for a contact
    /// </summary>
    public byte[] GenerateVCardQrCode(Contact contact, int pixelsPerModule = 10)
    {
        var vCard = GenerateVCard(contact);
        
        using var qrGenerator = new QRCodeGenerator();
        using var qrCodeData = qrGenerator.CreateQrCode(vCard, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(qrCodeData);
        
        return qrCode.GetGraphic(pixelsPerModule);
    }

    /// <summary>
    /// Generates a vCard 3.0 string for a contact
    /// </summary>
    private string GenerateVCard(Contact contact)
    {
        var vCard = new System.Text.StringBuilder();
        
        vCard.AppendLine("BEGIN:VCARD");
        vCard.AppendLine("VERSION:3.0");
        vCard.AppendLine($"FN:{EscapeVCardValue(contact.FullName)}");
        vCard.AppendLine($"N:{EscapeVCardValue(contact.FullName)};;;");
        
        if (!string.IsNullOrEmpty(contact.Email))
        {
            vCard.AppendLine($"EMAIL:{EscapeVCardValue(contact.Email)}");
        }
        
        if (!string.IsNullOrEmpty(contact.Phone))
        {
            vCard.AppendLine($"TEL:{EscapeVCardValue(contact.Phone)}");
        }
        
        if (!string.IsNullOrEmpty(contact.Address))
        {
            vCard.AppendLine($"ADR:;;{EscapeVCardValue(contact.Address)};;;;");
        }
        
        if (!string.IsNullOrEmpty(contact.Category))
        {
            vCard.AppendLine($"CATEGORIES:{EscapeVCardValue(contact.Category)}");
        }
        
        vCard.AppendLine("END:VCARD");
        
        return vCard.ToString();
    }

    /// <summary>
    /// Escapes special characters in vCard values
    /// </summary>
    private string EscapeVCardValue(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        
        return value
            .Replace("\\", "\\\\")
            .Replace(",", "\\,")
            .Replace(";", "\\;")
            .Replace("\n", "\\n");
    }
}

