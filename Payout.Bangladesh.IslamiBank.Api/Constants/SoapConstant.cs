namespace Payout.Bangladesh.IslamiBank.Api.Constants;

/// <summary>
/// Contains constant values used for SOAP client configuration and communication.
/// These constants define the standard SOAP client names and URL patterns
/// used throughout the application when communicating with partner SOAP services.
/// </summary>
public static class SoapConstant
{
    /// <summary>
    /// The default name identifier for the SOAP client configuration.
    /// Used to identify the primary SOAP client instance in dependency injection
    /// and when retrieving configured SOAP endpoints from the service container.
    /// </summary>
    public const string DEFAULT_CLIENT = "DefaultSoapClient";
    
    /// <summary>
    /// The base URL pattern for SOAP action headers.
    /// This constant can be configured to match the partner's SOAP service
    /// action namespace requirements and URL structure.
    /// </summary>
    public const string ACTION_BASE_URL = "https://ibblmtws.islamibankbd.com/ibblmtws/services/ImportFTTMsgWS";
}
