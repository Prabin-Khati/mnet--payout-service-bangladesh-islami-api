using System.Xml.Serialization;
namespace Payout.Bangladesh.IslamiBank.Api.Application.Queries.BalanceInquiry;

/// <summary>
/// Response model for balance inquiry operations.
/// Contains account balance information, available funds, and transaction limits
/// retrieved from the partner's banking or payment system.
/// </summary>
/// <remarks>
/// This response typically includes:
/// - Current account balance (available and ledger balance)
/// - Currency information and exchange rates
/// - Daily/monthly transaction limits
/// - Available credit or overdraft information
/// - Account status and restrictions
/// - Balance update timestamp
/// - Associated fees or charges for balance inquiries
/// 
/// The response structure should be customized based on the partner's API specification
/// and the specific balance information they provide in their balance inquiry responses.
/// </remarks>
public class BalanceInquiryResponse
{
    public Envelope Envelope { get; set; }
}

[XmlRoot(ElementName = "Envelope", Namespace = "http://www.w3.org/2003/05/soap-envelope")]
public class Envelope
{
    [XmlElement(ElementName = "Body")]
    public Body Body { get; set; }
}

public class Body
{
    [XmlElement(ElementName = "fetchBalanceResponse", Namespace = "http://service.ws.mt.ibbl")]
    public FetchBalanceResponse FetchBalanceResponse { get; set; }
}

public class FetchBalanceResponse
{
    [XmlElement(ElementName = "return", Namespace = "http://service.ws.mt.ibbl")]
    public string Return { get; set; }
}

public class BalanceDetail
{
    public bool Success { get; set; }
    public string Status { get; set; }
    public string Balance { get; set; }

    public static BalanceDetail Parse(string raw)
    {
        var parts = raw.Split('|');
        if (parts.Length == 1)
        {
            return new BalanceDetail
            {
                Success = parts[0] == "TRUE",
                Status = parts[0],
                Balance = parts[1]
            };
        }
        else
        {
            return new BalanceDetail
            {
                Success = false
            };
        }
    }

    public static BalanceDetail FromResponse(BalanceInquiryResponse response)
    {
        var raw = response?.Envelope?.Body?.FetchBalanceResponse?.Return;
        return string.IsNullOrWhiteSpace(raw) ? new BalanceDetail { Success = false } : Parse(raw);
    }
}
