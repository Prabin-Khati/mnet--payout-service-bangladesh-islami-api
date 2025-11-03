using System.Xml.Serialization;
using Payout.Bangladesh.IslamiBank.Api.Application.Queries.AccountInquiry;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Queries.StatusInquiry;

/// <summary>
/// Response model for transaction status inquiry operations.
/// Contains current transaction status, processing state, and settlement information
/// retrieved from the partner's transaction tracking system.
/// </summary>
/// <remarks>
/// This response typically includes:
/// - Current transaction status (pending, processing, completed, failed)
/// - Processing stage information and workflow state
/// - Settlement details and completion timestamps
/// - Partner transaction reference and tracking numbers
/// - Error codes or failure reasons if applicable
/// - Estimated completion time for pending transactions
/// - Final amounts and fees applied
/// 
/// The response structure should be customized based on the partner's API specification
/// and the specific status information they provide in their transaction status responses.
/// </remarks>
public class StatusInquiryResponse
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
    [XmlElement(ElementName = "fetchWSMessageStatusResponse", Namespace = "http://service.ws.mt.ibbl")]
    public FetchStatusResponse FetchStatusResponse { get; set; }
}

public class FetchStatusResponse
{
    [XmlElement(ElementName = "return", Namespace = "http://service.ws.mt.ibbl")]
    public string Return { get; set; }
}
public class StatusDetail
{
    public bool Success { get; set; }
    public string Status { get; set; }
    public string TransactionStatus { get; set; }

    public static StatusDetail Parse(string raw)
    {
        var parts = raw.Split('|');
        if (parts.Length == 1)
        {
            return new StatusDetail
            {
                Success = parts[0] == "TRUE",
                Status = parts[0],
                TransactionStatus = parts[1]
            };
        }
        else
        {
            return new StatusDetail
            {
                Success = false
            };
        }
    }

    public static StatusDetail FromResponse(StatusInquiryResponse response)
    {
        var raw = response?.Envelope?.Body?.FetchStatusResponse?.Return;
        return string.IsNullOrWhiteSpace(raw) ? new StatusDetail { Success = false } : Parse(raw);
    }
}
