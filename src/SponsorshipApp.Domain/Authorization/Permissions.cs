namespace SponsorshipApp.Domain.Authorization;

/// <summary>
/// Catalogue of every permission the system knows about. Used to:
///  - seed built-in roles
///  - validate role-permission assignments
///  - drive the admin "permission matrix" UI
/// </summary>
public static class Permissions
{
    public static class Request
    {
        public const string Read = "request.read";
        public const string Create = "request.create";
        public const string Update = "request.update";
        public const string Delete = "request.delete";
        public const string Submit = "request.submit";
        public const string Cancel = "request.cancel";
        public const string ManagerApprove = "request.manager.approve";
        public const string ManagerReject = "request.manager.reject";
        public const string FinanceApprove = "request.finance.approve";
        public const string FinanceReject = "request.finance.reject";
    }

    /// <summary>Every permission known to the system, grouped by feature.</summary>
    public static readonly IReadOnlyList<PermissionDescriptor> All = new[]
    {
        new PermissionDescriptor("Request", Request.Read,            "GET",    "View requests"),
        new PermissionDescriptor("Request", Request.Create,          "POST",   "Create a request (draft)"),
        new PermissionDescriptor("Request", Request.Update,          "PUT",    "Edit a draft request"),
        new PermissionDescriptor("Request", Request.Delete,          "DELETE", "Delete a request (reserved)"),
        new PermissionDescriptor("Request", Request.Submit,          "POST",   "Submit a draft for approval"),
        new PermissionDescriptor("Request", Request.Cancel,          "POST",   "Cancel a request"),
        new PermissionDescriptor("Request", Request.ManagerApprove,  "POST",   "Manager approves a request"),
        new PermissionDescriptor("Request", Request.ManagerReject,   "POST",   "Manager rejects a request"),
        new PermissionDescriptor("Request", Request.FinanceApprove,  "POST",   "Finance approves a request"),
        new PermissionDescriptor("Request", Request.FinanceReject,   "POST",   "Finance rejects a request"),
    };

    public static readonly HashSet<string> AllKeys = All.Select(p => p.Key).ToHashSet();
}

public record PermissionDescriptor(string Feature, string Key, string HttpVerb, string Description);
