import { expect, test, type Page } from '@playwright/test';
import { HomePage } from '../../src/ui/home-page.ts';
import { randomGuest, ReservationPage } from '../../src/ui/reservation-page.ts';
import { futureStay, isoDate } from '../../src/test-data.ts';
import { Issue, knownBug } from '../../src/known-bug.ts';

const cleaningFee = 25;
const serviceFee = 15;

/** Opens the reservation page of the first room listed on the home page. */
async function openFirstRoom(page: Page, checkin: Date, checkout: Date): Promise<ReservationPage> {
  const roomId = await (await new HomePage(page).open()).firstRoomId();
  return new ReservationPage(page).open(roomId, checkin, checkout);
}

/** Books the first room for the stay and waits for the confirmation. */
async function bookFirstRoom(page: Page, checkin: Date, checkout: Date): Promise<void> {
  const reservation = await openFirstRoom(page, checkin, checkout);
  await reservation.openGuestForm();
  await reservation.submitGuest(randomGuest());
  await expect(reservation.confirmation).toBeVisible();
}

test.describe('booking a room', () => {
  test('with a valid guest, confirms the booked dates', { tag: ['@smoke', '@e2e'] }, async ({ page }) => {
    const { checkin, checkout } = futureStay(2);
    const reservation = await openFirstRoom(page, checkin, checkout);

    await reservation.openGuestForm();
    await reservation.submitGuest(randomGuest());

    await expect(reservation.confirmation).toBeVisible();
    await expect(reservation.confirmation).toContainText(`${isoDate(checkin)} - ${isoDate(checkout)}`);
  });

  test('marks the booked dates as unavailable in the calendar', { tag: '@e2e' }, async ({ page }) => {
    const { checkin, checkout } = futureStay(2);
    await bookFirstRoom(page, checkin, checkout);

    // A fresh visit for other dates: the calendar must now block the booked stay.
    const other = futureStay(1);
    const later = await openFirstRoom(page, other.checkin, other.checkout);
    await later.showMonth(checkin);

    await expect(later.unavailableInWeekOf(checkin)).not.toHaveCount(0);
  });

  test(
    'for dates already booked, is refused by the backend but crashes the page',
    knownBug(Issue.DoubleBookingCrashesPage, '@e2e'),
    async ({ page }) => {
      const { checkin, checkout } = futureStay(2);
      await bookFirstRoom(page, checkin, checkout);

      const second = await openFirstRoom(page, checkin, checkout);
      await second.openGuestForm();
      const refusal = page.waitForResponse(
        (r) => r.request().method() === 'POST' && r.url().endsWith('/ui-api/booking'),
      );
      await second.submitGuest(randomGuest());

      expect((await refusal).status(), 'the backend refuses overlapping dates; that part is correct').toBe(409);
      await expect(page.getByRole('heading', { name: 'This page couldn’t load' })).toBeVisible();
      await expect(second.confirmation).not.toBeVisible();
    },
  );

  test('with an empty guest form, shows the validation errors', async ({ page }) => {
    const { checkin, checkout } = futureStay();
    const reservation = await openFirstRoom(page, checkin, checkout);

    await reservation.openGuestForm();
    await reservation.reserveNowButton.click();

    await expect.soft(reservation.validationAlert).toContainText('Firstname should not be blank');
    await expect.soft(reservation.validationAlert).toContainText('Lastname should not be blank');
    await expect.soft(reservation.validationAlert).toContainText('size must be between 11 and 21');
    await expect(reservation.confirmation).not.toBeVisible();
  });
});

test.describe('price summary', () => {
  // The expected nightly rate comes from the room list on the home page, not from the page under test.
  async function openFirstRoomWithPrice(page: Page, nights: number) {
    const home = await new HomePage(page).open();
    const roomId = await home.firstRoomId();
    const nightly = await home.nightlyPriceOnCard(roomId);
    const { checkin, checkout } = futureStay(nights);
    return { nightly, reservation: await new ReservationPage(page).open(roomId, checkin, checkout) };
  }

  for (const nights of [2, 3, 7]) {
    test(`for ${nights} nights, adds the nightly rate and both fees`, async ({ page }) => {
      const { nightly, reservation } = await openFirstRoomWithPrice(page, nights);

      await expect(reservation.priceSummary).toContainText(`£${nightly} x ${nights} nights£${nightly * nights}`);
      await expect(reservation.priceSummary).toContainText(`Total£${nightly * nights + cleaningFee + serviceFee}`);
    });
  }

  test('for one night, says "1 nights" instead of "1 night"', knownBug(Issue.OneNightLabel), async ({ page }) => {
    const { nightly, reservation } = await openFirstRoomWithPrice(page, 1);

    await expect(reservation.priceSummary).toContainText(`£${nightly} x 1 nights£${nightly}`);
    await expect(reservation.priceSummary).toContainText(`Total£${nightly + cleaningFee + serviceFee}`);
  });
});
