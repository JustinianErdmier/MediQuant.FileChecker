namespace FileAuditor.Common.Constants.Dialogues;

/// <summary>The entry fields of the Database and Table dialogues, so that an error can name the one to focus.</summary>
public enum SetupFields
{
    /// <summary>The server of a database.</summary>
    Server,

    /// <summary>The database name.</summary>
    Database,

    /// <summary>The table name.</summary>
    Table,

    /// <summary>The name of the column holding file paths.</summary>
    PathColumn,

    /// <summary>The name of the optional ID column.</summary>
    IdColumn
}
