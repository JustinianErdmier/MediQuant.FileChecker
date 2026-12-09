namespace FileAuditor.Common.Errors;

/// <summary>The expected failures of entering a database or a table in the SQL Setup dialogues.</summary>
public static class SetupErrors
{
    /// <summary>The metadata key under which every error carries the field to focus.</summary>
    public const string FieldKey = "Field";

    /// <summary>Creates the error for a required field that is empty.</summary>
    /// <param name="field">The empty field.</param>
    /// <param name="label">The field's label, which may carry an access key underscore and a colon.</param>
    /// <returns>A validation error with code <c>Setup.Required</c>, for example <c>Enter the path column.</c>.</returns>
    public static Error Required(SetupFields field, string label)
        => Error.Validation(code: "Setup.Required",
                            $"Enter the {label.Replace(oldValue: "_", newValue: "").TrimEnd(trimChar: ':').ToLowerInvariant()}.",
                            new Dictionary<string, object>
                            {
                                [FieldKey] = field
                            });

    /// <summary>Creates the error for a database that is already in the list.</summary>
    /// <returns>A validation error with code <c>Setup.DuplicateDatabase</c>.</returns>
    public static Error DuplicateDatabase()
        => Error.Validation(code: "Setup.DuplicateDatabase",
                            description: "This database is already in the list.",
                            new Dictionary<string, object>
                            {
                                [FieldKey] = SetupFields.Database
                            });

    /// <summary>Creates the error for a table that is already in the database.</summary>
    /// <returns>A validation error with code <c>Setup.DuplicateTable</c>.</returns>
    public static Error DuplicateTable()
        => Error.Validation(code: "Setup.DuplicateTable",
                            description: "This table is already in the database.",
                            new Dictionary<string, object>
                            {
                                [FieldKey] = SetupFields.Table
                            });

    /// <summary>Creates a copy of an error that names the field to focus.</summary>
    /// <param name="error">The error to copy.</param>
    /// <param name="field">The field the error concerns.</param>
    /// <returns>A validation error with the same code and description as <paramref name="error" />.</returns>
    public static Error ForField(Error error, SetupFields field)
        => Error.Validation(error.Code,
                            error.Description,
                            new Dictionary<string, object>
                            {
                                [FieldKey] = field
                            });

    /// <summary>Gets the field an error asks to focus.</summary>
    /// <param name="error">An error from a dialogue's validation.</param>
    /// <returns>The field the error names, or <see langword="null" /> when it names none.</returns>
    public static SetupFields? FieldOf(Error error) => error.Metadata?.GetValueOrDefault(FieldKey) as SetupFields?;
}
