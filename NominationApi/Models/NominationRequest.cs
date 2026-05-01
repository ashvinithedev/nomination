namespace NominationApi.Models;

public class NominationRequest
{
    public string Name { get; set; } = string.Empty;
    public string EmpNo { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string EventLocation { get; set; } = string.Empty;
    public string EventName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string ReferredBy { get; set; } = string.Empty;
}
