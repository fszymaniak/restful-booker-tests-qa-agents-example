import type { Locator, Page } from '@playwright/test';
import { email, firstName, phone, sentence, uniqueTag } from '../test-data.ts';

export interface ContactMessage {
  name: string;
  email: string;
  phone: string;
  subject: string;
  body: string;
}

/** A valid contact message; name and subject carry a unique tag. */
export function randomContactMessage(overrides: Partial<ContactMessage> = {}): ContactMessage {
  const tag = uniqueTag();
  return {
    name: `${firstName()} ${tag}`,
    email: email(),
    phone: phone(),
    subject: `Question ${tag}`,
    body: sentence(30),
    ...overrides,
  };
}

/** The public front page of the B&B: room list and contact form. */
export class HomePage {
  readonly roomCards: Locator;
  readonly contactSection: Locator;
  readonly contactAlerts: Locator;

  constructor(private readonly page: Page) {
    this.roomCards = page.locator('.room-card');
    this.contactSection = page.locator('#contact');
    this.contactAlerts = this.contactSection.locator('.alert');
  }

  async open(): Promise<this> {
    await this.page.goto('/');
    return this;
  }

  bookNowLink(card: Locator): Locator {
    return card.getByRole('link', { name: 'Book now' });
  }

  /** The id of the first room listed, read from its "Book now" link (rooms change on the shared demo). */
  async firstRoomId(): Promise<number> {
    const href = await this.bookNowLink(this.roomCards.first()).getAttribute('href');
    const id = href?.match(/\/reservation\/(\d+)/)?.[1];
    if (id === undefined) {
      throw new Error(`The first room has no booking link (href: ${href}).`);
    }
    return Number(id);
  }

  /** Nightly price shown on the room's card, e.g. 100 for "£100 per night". */
  async nightlyPriceOnCard(roomId: number): Promise<number> {
    const card = this.roomCards.filter({ has: this.page.locator(`a[href^='/reservation/${roomId}?']`) });
    const text = await card.locator('.card-footer .fw-bold').first().innerText();
    const price = text.match(/£(\d+)/)?.[1];
    if (price === undefined) {
      throw new Error(`No price on the card of room ${roomId}: "${text}".`);
    }
    return Number(price);
  }

  async sendMessage(message: ContactMessage): Promise<void> {
    await this.page.getByTestId('ContactName').fill(message.name);
    await this.page.getByTestId('ContactEmail').fill(message.email);
    await this.page.getByTestId('ContactPhone').fill(message.phone);
    await this.page.getByTestId('ContactSubject').fill(message.subject);
    await this.page.getByTestId('ContactDescription').fill(message.body);
    await this.submitContactForm();
  }

  async submitContactForm(): Promise<void> {
    await this.contactSection.getByRole('button', { name: 'Submit' }).click();
  }
}
