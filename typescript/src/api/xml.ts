import { Booking } from './schemas.ts';

/**
 * Just enough XML for restful-booker: elements and text, no attributes, namespaces or CDATA.
 * The API's XML is that simple, so a dependency would add more than it checks.
 */

export interface XmlElement {
  name: string;
  children: XmlElement[];
  text: string;
}

const entities: Record<string, string> = { amp: '&', lt: '<', gt: '>', quot: '"', apos: "'" };

function escape(value: string): string {
  return value.replace(/[&<>]/g, c => `&${Object.keys(entities).find(k => entities[k] === c)};`);
}

function unescape(value: string): string {
  return value.replace(/&(amp|lt|gt|quot|apos);/g, (_, name: string) => entities[name]!);
}

/** The XML request body of POST /booking, in the shape of the API docs' example. */
export function bookingToXml(booking: Booking): string {
  const element = (name: string, value: string | number | boolean) => `<${name}>${escape(String(value))}</${name}>`;
  return (
    '<booking>' +
    element('firstname', booking.firstname) +
    element('lastname', booking.lastname) +
    element('totalprice', booking.totalprice) +
    element('depositpaid', booking.depositpaid) +
    '<bookingdates>' +
    element('checkin', booking.bookingdates.checkin) +
    element('checkout', booking.bookingdates.checkout) +
    '</bookingdates>' +
    (booking.additionalneeds === undefined ? '' : element('additionalneeds', booking.additionalneeds)) +
    '</booking>'
  );
}

/** Parses a document into its root element; malformed XML throws with the reason. */
export function parseXml(text: string): XmlElement {
  const body = text.replace(/^\s*<\?xml[^>]*\?>/, '');
  const stack: XmlElement[] = [];
  let root: XmlElement | undefined;
  for (const [, closing, name, content] of body.matchAll(/<(\/?)([\w.-]+)>|([^<]+)/g)) {
    if (content !== undefined) {
      if (stack.length > 0) {
        stack.at(-1)!.text += unescape(content);
      } else if (content.trim() !== '') {
        throw new Error(`Text outside the root element: ${content.trim()}`);
      }
    } else if (closing === '') {
      if (root !== undefined && stack.length === 0) {
        throw new Error(`More than one root element: <${name}>`);
      }
      const element: XmlElement = { name: name!, children: [], text: '' };
      (stack.at(-1)?.children ?? []).push(element);
      stack.push(element);
      root ??= element;
    } else if (stack.pop()?.name !== name) {
      throw new Error(`Unexpected </${name}>`);
    }
  }
  if (root === undefined || stack.length > 0) {
    throw new Error(`Not a complete XML document: ${text}`);
  }
  return root;
}

/** The child element of that name; a missing one fails with the parent's name. */
export function child(parent: XmlElement, name: string): XmlElement {
  const found = parent.children.find(element => element.name === name);
  if (found === undefined) {
    throw new Error(`<${parent.name}> has no <${name}>`);
  }
  return found;
}

/** Reads a <booking> element against the same strict contract as JSON bookings. */
export function bookingFromXml(booking: XmlElement): Booking {
  const text = (parent: XmlElement, name: string) => child(parent, name).text;
  const flag = text(booking, 'depositpaid');
  if (flag !== 'true' && flag !== 'false') {
    throw new Error(`<depositpaid> is not a boolean: ${flag}`);
  }
  const dates = child(booking, 'bookingdates');
  const additional = booking.children.find(element => element.name === 'additionalneeds');
  return Booking.parse({
    firstname: text(booking, 'firstname'),
    lastname: text(booking, 'lastname'),
    totalprice: Number(text(booking, 'totalprice')),
    depositpaid: flag === 'true',
    bookingdates: { checkin: text(dates, 'checkin'), checkout: text(dates, 'checkout') },
    ...(additional === undefined ? {} : { additionalneeds: additional.text }),
  });
}
