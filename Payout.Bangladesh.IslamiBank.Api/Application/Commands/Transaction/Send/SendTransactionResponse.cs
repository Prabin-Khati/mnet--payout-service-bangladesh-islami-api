using System.Xml.Serialization;
using Payout.Bangladesh.IslamiBank.Api.Application.Queries.StatusInquiry;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Commands.Transaction.Send;

/// <summary>
/// Response model for immediate transaction sending operations.
/// Contains the final transaction execution results for single-phase transaction processing
/// where money transfers are processed immediately without separate quote and confirm steps.
/// </summary>
/// <remarks>
/// This response typically includes:
/// - Final transaction status (successful, failed, pending)
/// - Transaction reference number from the partner
/// - Execution timestamp and processing details
/// - Settlement information and tracking data
/// - Any fees charged or exchange rates applied
/// - Error codes or messages if the transaction failed
/// 
/// The response structure should be customized based on the partner's API specification
/// and the specific data points they provide in their immediate transaction responses.
/// </remarks>
public class SendTransactionResponse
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
    [XmlElement(ElementName = "directCreditWSMessageResponse", Namespace = "http://service.ws.mt.ibbl")]
    public DirectCreditResponse DirectCreditResponse { get; set; }
}

public class DirectCreditResponse
{
    [XmlElement(ElementName = "return", Namespace = "http://service.ws.mt.ibbl")]
    public string Return { get; set; }
}

public class SendTxnDetail
{
    public bool Success { get; set; }
    public string Status { get; set; }
    public string ResponseCode { get; set; }

    public static SendTxnDetail Parse(string raw)
    {
        var parts = raw.Split('|');
        if (parts.Length == 1)
        {
            return new SendTxnDetail
            {
                Success = parts[0] == "TRUE",
                Status = parts[0],
                ResponseCode = parts[1]
            };
        }
        else
        {
            return new SendTxnDetail
            {
                Success = false
            };
        }
    }

    public static SendTxnDetail FromResponse(SendTransactionResponse response)
    {
        var raw = response?.Envelope?.Body?.DirectCreditResponse?.Return;
        return string.IsNullOrWhiteSpace(raw) ? new SendTxnDetail { Success = false } : Parse(raw);
    }
}
