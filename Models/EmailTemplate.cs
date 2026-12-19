using System.ComponentModel.DataAnnotations;
using Tokens.Components;

namespace Tokens.Models;

public sealed record EmailTemplateDefinition(
    string Id,
    string Name,
    string Description,
    string DefaultSubject,
    string DefaultBody,
    IReadOnlyList<TokenTextArea.Token> Tokens,
    IReadOnlyList<string> RequiredTokens,
    IReadOnlyDictionary<string, string> DefaultSampleValues);

public sealed class EmailTemplateDraft : IValidatableObject
{
    public EmailTemplateDraft(EmailTemplateDefinition definition)
    {
        Definition = definition;
        Subject = definition.DefaultSubject;
        Body = definition.DefaultBody;
    }

    public EmailTemplateDefinition Definition { get; }

    [Required(ErrorMessage = "Enter a subject line.")]
    public string Subject { get; set; }

    [Required(ErrorMessage = "Enter an email message.")]
    public string Body { get; set; }

    public bool IsModified =>
        !string.Equals(Subject, Definition.DefaultSubject, StringComparison.Ordinal) ||
        !string.Equals(Body, Definition.DefaultBody, StringComparison.Ordinal);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var allowedTokens = Definition.Tokens
            .Select(t => t.Text)
            .ToHashSet(StringComparer.Ordinal);

        var unknownSubjectTokens = TemplateTokenParser.FindUnknownTokens(Subject, allowedTokens);
        if (unknownSubjectTokens.Count > 0)
        {
            yield return new ValidationResult(
                $"Unknown token in subject: {string.Join(", ", unknownSubjectTokens)}.",
                [nameof(Subject)]);
        }

        var unknownBodyTokens = TemplateTokenParser.FindUnknownTokens(Body, allowedTokens);
        if (unknownBodyTokens.Count > 0)
        {
            yield return new ValidationResult(
                $"Unknown token in message: {string.Join(", ", unknownBodyTokens)}.",
                [nameof(Body)]);
        }

        var combined = $"{Subject}\n{Body}";
        var missingRequired = Definition.RequiredTokens
            .Where(token => !combined.Contains(token, StringComparison.Ordinal))
            .ToList();

        if (missingRequired.Count > 0)
        {
            yield return new ValidationResult(
                $"Include required token{(missingRequired.Count == 1 ? "" : "s")}: {string.Join(", ", missingRequired)}.",
                [nameof(Body)]);
        }
    }
}

public static class EmailTemplateCatalog
{
    public static IReadOnlyList<EmailTemplateDefinition> All { get; } =
    [
        new(
            Id: "request-approved",
            Name: "Request approved",
            Description: "Notify a customer when a submitted request is ready for approval.",
            DefaultSubject: "Request %%RequestNumber%% is ready for review",
            DefaultBody: "Hello %%CustomerName%%,\n\nYour request (%%RequestNumber%%) has been reviewed and is ready for your sign-off.\n\nReview and approve here: %%ApprovalLink%%",
            Tokens:
            [
                new("Customer name", "%%CustomerName%%"),
                new("Request number", "%%RequestNumber%%"),
                new("Approval link", "%%ApprovalLink%%")
            ],
            RequiredTokens: ["%%ApprovalLink%%"],
            DefaultSampleValues: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["%%CustomerName%%"] = "Claire Bennett",
                ["%%RequestNumber%%"] = "REQ-4821",
                ["%%ApprovalLink%%"] = "https://portal.example.com/approvals/4821"
            }),
        new(
            Id: "action-required",
            Name: "Action required",
            Description: "Prompt a customer for missing documents before a deadline.",
            DefaultSubject: "Action needed on %%RequestNumber%% by %%DueDate%%",
            DefaultBody: "Hello %%CustomerName%%,\n\nWe need one remaining detail to keep request %%RequestNumber%% moving. Please complete the update by %%DueDate%%.\n\nUpload documents: %%ActionLink%%",
            Tokens:
            [
                new("Customer name", "%%CustomerName%%"),
                new("Request number", "%%RequestNumber%%"),
                new("Due date", "%%DueDate%%"),
                new("Action link", "%%ActionLink%%")
            ],
            RequiredTokens: ["%%DueDate%%", "%%ActionLink%%"],
            DefaultSampleValues: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["%%CustomerName%%"] = "Marcus Vance",
                ["%%RequestNumber%%"] = "REQ-5104",
                ["%%DueDate%%"] = "December 24, 2026",
                ["%%ActionLink%%"] = "https://portal.example.com/upload/5104"
            }),
        new(
            Id: "follow-up",
            Name: "Follow-up check-in",
            Description: "Check in after delivery with direct contact details.",
            DefaultSubject: "Checking in on your setup, %%CustomerName%%",
            DefaultBody: "Hi %%CustomerName%%,\n\nThis is %%AccountOwner%% following up to make sure everything is running smoothly. Reply directly or reach our team at %%SupportEmail%% if anything needs attention.",
            Tokens:
            [
                new("Customer name", "%%CustomerName%%"),
                new("Account owner", "%%AccountOwner%%"),
                new("Support email", "%%SupportEmail%%")
            ],
            RequiredTokens: ["%%SupportEmail%%"],
            DefaultSampleValues: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["%%CustomerName%%"] = "Priya Nair",
                ["%%AccountOwner%%"] = "Daniel Brooks",
                ["%%SupportEmail%%"] = "support@example.com"
            })
    ];
}
