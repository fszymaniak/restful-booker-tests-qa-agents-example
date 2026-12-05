using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;

namespace RestfulBooker.Tests.Common;

/// <summary>
/// Marks a test that pins down a known defect of the system under test.
/// The test asserts the CURRENT (wrong) behaviour, so it stays green while the bug exists
/// and turns red when the bug is fixed: that is the signal to close the linked issue and
/// rewrite the test to expect the correct behaviour.
/// Adds the category "KnownBug" and an "Issue" property with the issue link.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public sealed class KnownBugAttribute(int issueNumber) : NUnitAttribute, IApplyToTest
{
    public const string Category = "KnownBug";

    public int IssueNumber { get; } = issueNumber;

    public void ApplyToTest(Test test)
    {
        ArgumentNullException.ThrowIfNull(test);
        test.Properties.Add(PropertyNames.Category, Category);
        test.Properties.Add("Issue", $"{KnownBugs.IssuesUrl}/{IssueNumber}");
    }
}

public static class KnownBugs
{
    public const string IssuesUrl = "https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues";
}
