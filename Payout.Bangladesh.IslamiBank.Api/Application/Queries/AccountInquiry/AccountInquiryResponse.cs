using System.Xml.Serialization;

namespace Payout.Bangladesh.IslamiBank.Api.Application.Queries.AccountInquiry;

/// <summary>
/// Response model for account validation and inquiry operations.
/// Contains account verification results including account existence, name matching,
/// and account details retrieved from the partner's banking system.
/// </summary>
/// <remarks>
/// This response typically includes:
/// - Account validation status (valid, invalid, name-mismatch)
/// - Account holder name verification results
/// - Account type and status information
/// - Available account details (balance, limits, etc.)
/// - Bank-specific account identifiers and codes
/// - Error codes or messages if validation failed
/// - Additional account metadata and restrictions
/// 
/// The response structure should be customized based on the partner's API specification
/// and the specific account information they provide during validation processes.
/// </remarks>
public class AccountInquiryResponse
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
    [XmlElement(ElementName = "fetchAccountDetailResponse", Namespace = "http://service.ws.mt.ibbl")]
    public FetchAccountDetailResponse FetchAccountDetailResponse { get; set; }
}

public class FetchAccountDetailResponse
{
    [XmlElement(ElementName = "return", Namespace = "http://service.ws.mt.ibbl")]
    public string Return { get; set; }
}



public class AccountDetail
{
    public bool Success { get; set; }
    public string Status { get; set; }
    public string AccountNumber { get; set; }
    public string AccountHolderName { get; set; }
    public string FatherName { get; set; }

    public static AccountDetail Parse(string raw)
    {
        var parts = raw.Split('|');
        if (parts.Length >= 2)
        {
            return new AccountDetail
            {
                Success = parts[0] == "TRUE",
                Status = parts[0],
                AccountNumber = parts[1],
                AccountHolderName = parts[2],
                FatherName = parts[3]
            };
        }
        else
        {
            return new AccountDetail
            {
                Success = false,
                Status = parts[0],
                AccountNumber = "",
                AccountHolderName = "",
                FatherName = ""
            };
        }
    }

    public static AccountDetail FromResponse(AccountInquiryResponse response)
    {
        var raw = response?.Envelope?.Body?.FetchAccountDetailResponse?.Return;
        return string.IsNullOrWhiteSpace(raw) ? new AccountDetail { Success = false } : Parse(raw);
    }
}
