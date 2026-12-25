namespace RestfulBooker.Api.Tests.Infrastructure;

/// <summary>GitHub issue numbers of the known defects of restful-booker. See docs/known-bugs.md.</summary>
internal static class Issues
{
    public const int CheckinFilterExcludesSameDay = 1;
    public const int CheckoutFilterIsInverted = 2;
    public const int InvalidDateFilterReturns500 = 3;
    public const int MissingFieldsReturn500 = 4;
    public const int FormUrlEncodedResponseIsBroken = 5;
    public const int DecimalPriceIsTruncated = 6;
    public const int NonNumericPriceStoredAsNull = 7;
    public const int InvalidDateStoredAsNaN = 8;
    public const int CheckoutBeforeCheckinAccepted = 9;
    public const int MissingBookingReturns405 = 10;
    public const int BadCredentialsReturn200 = 11;
    public const int XmlWithCharsetReturns500 = 12;
    public const int UnsupportedAcceptReturns418ButStores = 14;
    public const int XmlServedAsTextHtml = 15;
    public const int XmlDepositPaidFalseStoredAsTrue = 16;
    public const int FormDepositPaidFalseStoredAsTrue = 36;
}
