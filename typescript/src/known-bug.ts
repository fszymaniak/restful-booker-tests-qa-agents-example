import type { TestDetails } from '@playwright/test';

const issues = 'https://github.com/fszymaniak/restful-booker-tests-qa-agents-example/issues';

/** Issue numbers of docs/known-bugs.md that the TypeScript suites pin down. */
export const Issue = {
  CheckinFilterExcludesSameDay: 1,
  CheckoutFilterIsInverted: 2,
  InvalidDateFilterReturns500: 3,
  MissingFieldsReturn500: 4,
  FormUrlEncodedResponseIsBroken: 5,
  DecimalPriceIsTruncated: 6,
  NonNumericPriceStoredAsNull: 7,
  InvalidDateStoredAsNaN: 8,
  CheckoutBeforeCheckinAccepted: 9,
  MissingBookingReturns405: 10,
  BadCredentialsReturn200: 11,
  XmlWithCharsetReturns500: 12,
  UnsupportedAcceptReturns418ButStores: 14,
  XmlServedAsTextHtml: 15,
  XmlDepositPaidFalseStoredAsTrue: 16,
  OneNightLabel: 17,
  DoubleBookingCrashesPage: 18,
  FormDepositPaidFalseStoredAsTrue: 36,
} as const;

/**
 * Marks a test that asserts the current, wrong behaviour of a known bug (see docs/known-bugs.md).
 * It stays green while the bug exists and turns red when it is fixed.
 * Filter with `--grep @known-bug` or `--grep-invert @known-bug`; the report links the issue.
 */
export function knownBug(issue: number, ...tags: `@${string}`[]): TestDetails {
  return {
    tag: ['@known-bug', ...tags],
    annotation: { type: 'known-bug', description: `${issues}/${issue}` },
  };
}
