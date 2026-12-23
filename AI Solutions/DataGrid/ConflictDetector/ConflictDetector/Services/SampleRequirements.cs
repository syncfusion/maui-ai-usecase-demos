using ConflictDetector.Models;

namespace ConflictDetector.Services;

public static class SampleRequirements
{
    public static IReadOnlyList<Requirement> Build()
    {
        var required = new (string Id, string Text)[]
        {
            ("R001", "Guest users can access reports."),
            ("R015", "Authentication is required for all reports."),
            ("R020", "Users can permanently delete records."),
            ("R021", "Records must be retained for seven years."),
            ("R030", "Passwordless authentication is mandatory."),
            ("R031", "Username and password authentication is required."),
            ("R040", "Users can export reports to PDF."),
            ("R041", "Reports must be watermarked before export.")
        };

        var extras = new[]
        {
            "Managers can approve purchase orders above $10,000.",
            "Purchase orders above $10,000 require two approvers.",
            "The catalog displays product names and prices.",
            "Customers can save a shipping address.",
            "Invoices include a unique invoice number.",
            "Support tickets can be assigned to an agent.",
            "Agents can add internal notes to a ticket.",
            "The mobile app supports English and Spanish.",
            "Session timeout is 30 minutes of inactivity.",
            "Users can reset a forgotten password by email.",
            "Audit logs record who changed a requirement.",
            "Dashboards refresh every five minutes.",
            "Vendors can upload compliance certificates.",
            "Certificates expire after 12 months.",
            "The search box matches requirement text.",
            "Exported files use the company logo.",
            "Project status is visible to all team members.",
            "Closed projects are read-only.",
            "Notifications can be turned off per user.",
            "A weekly summary email is optional.",
            "Data retention reviews happen each quarter.",
            "Legal can place a hold on selected records.",
            "Held records cannot be deleted until the hold is released.",
            "Guest checkout is not offered for subscriptions.",
            "Subscription changes take effect on the next billing date.",
            "API clients authenticate with a client credential.",
            "Public marketing pages do not require a login.",
            "Admin pages require an administrator role.",
            "Role changes are effective immediately.",
            "The help center is available without signing in.",
            "Report schedules run in the user's time zone.",
            "Scheduled reports are emailed to the owner.",
            "Owners can share a report with a named group.",
            "Shared reports respect the recipient's permissions.",
            "Bulk import rejects rows with a blank identifier.",
            "Import summaries list skipped rows.",
            "The product catalog is searchable by SKU.",
            "SKUs are unique within a catalog.",
            "Prices are shown in the account currency.",
            "Tax is calculated at checkout.",
            "Refunds are issued to the original payment method.",
            "Partial refunds are allowed on open orders.",
            "Shipped orders cannot be cancelled.",
            "Customers can track a shipment by number.",
            "Warehouse staff can mark an item as picked.",
            "Picked items decrement available stock.",
            "Low-stock alerts fire below the reorder point.",
            "Reorder points are set per warehouse.",
            "Training records are kept for three years.",
            "Employees can view their own training history.",
            "Contractors do not receive employee benefits.",
            "Benefit enrollment opens each November."
        };

        var list = new List<Requirement>();
        foreach (var item in required)
            list.Add(new Requirement { Id = item.Id, RequirementText = item.Text });

        var number = 100;
        foreach (var text in extras)
        {
            list.Add(new Requirement { Id = $"R{number}", RequirementText = text });
            number++;
        }

        return list;
    }
}
