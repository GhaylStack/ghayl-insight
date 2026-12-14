namespace GhaylInsight.Modules.Auditing.Contracts;

/// <summary>Keep the property change in the audit trail but redact both values.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class AuditSensitiveAttribute : Attribute;
