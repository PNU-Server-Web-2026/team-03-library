using Microsoft.AspNetCore.OutputCaching;

namespace LibraryManagement.Api.Common.Caching;

public static class OutputCachePolicies
{
    public const string BookCopiesList = "book-copies-list";
    public const string BookCopiesTag = "book-copies";
}
