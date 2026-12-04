import assert from 'node:assert/strict';
import { test } from 'node:test';
import { initials } from './initials.ts';

test("a placeholder shows a character's initials, and a number for an ordinal in their name", () => {
  assert.equal(initials('Frodo'), 'F');
  assert.equal(initials('Éomer'), 'É');
  assert.equal(initials('The Witch-king'), 'WK');
  assert.equal(initials('The first Black Rider'), 'R1');
  assert.equal(initials('The eighth Black Rider'), 'R8');
  assert.equal(initials('Lord of the Nazgûl'), 'LN');
});

test('a king numbered in roman numerals shows the number, as a rider numbered by an ordinal does', () => {
  assert.equal(initials('Bard II'), 'B2');
  assert.equal(initials('Brand IV the Bold'), 'B4');
  assert.equal(initials('King Brand'), 'KB');
});
