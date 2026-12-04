namespace CraftFlow.Wpf.Constants;

public static class AuditConstants
{
    public const int DEFAULT_LOOKBACK_DAYS = -7;

    public const string ACTION_ADDED = "Added";
    public const string ACTION_MODIFIED = "Modified";
    public const string ACTION_DELETED = "Deleted";

    public const string QUERY_PARAM_SEARCH = "searchTerm";
    public const string QUERY_PARAM_ACTION = "action";
    public const string QUERY_PARAM_FROM_DATE = "fromDate";
    public const string QUERY_PARAM_TO_DATE = "toDate";
    public const string QUERY_DATE_FORMAT = "yyyy-MM-dd";

    public const string CSV_DATETIME_FORMAT = "yyyy-MM-dd HH:mm:ss";
    public const string EXPORT_FILE_NAME = "audit_export.csv";
}