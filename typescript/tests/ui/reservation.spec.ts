import { expect, test, type Page } from '@playwright/test';
import { HomePage } from '../../src/ui/home-page.ts';
import { ReservationPage } from '../../src/ui/reservation-page.ts';
import { futureStay } from '../../src/test-data.ts';
import { Issue, knownBug } from '../../src/known-bug.ts';

const cleaningFee = 25;
const serviceFee = 15;

test.describe('price summary', () => {
  // The expected nightly rate comes from the room list on the home page, not from the page under test.
  async function openFirstRoom(page: Page, nights: number) {
    const home = await new HomePage(page).open();
    const roomId = await home.firstRoomId();
    const nightly = await home.nightlyPriceOnCard(roomId);
    const { checkin, checkout } = futureStay(nights);
    return { nightly, reservation: await new ReservationPage(page).open(roomId, checkin, checkout) };
  }

  test('for three nights, adds the nightly rate and both fees', async ({ page }) => {
    const { nightly, reservation } = await openFirstRoom(page, 3);

    await expect(reservation.priceSummary).toContainText(`£${nightly} x 3 nights£${nightly * 3}`);
    await expect(reservation.priceSummary).toContainText(`Total£${nightly * 3 + cleaningFee + serviceFee}`);
  });

  test('for one night, says "1 nights" instead of "1 night"', knownBug(Issue.OneNightLabel), async ({ page }) => {
    const { nightly, reservation } = await openFirstRoom(page, 1);

    await expect(reservation.priceSummary).toContainText(`£${nightly} x 1 nights£${nightly}`);
    await expect(reservation.priceSummary).toContainText(`Total£${nightly + cleaningFee + serviceFee}`);
  });
});
