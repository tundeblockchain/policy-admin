# Reviewing saved quotations

Use synthetic customers and the published configuration from the
[quotation walkthrough](publication-review.md). The examples use a rate of £1.25
per £1,000 plus a £10 annual fee. Adjust the expected values for other fixtures.

## PAS-23 — Revisions and comparisons

1. Calculate a 20-year monthly quick quote for a non-smoker aged 35 at inception.
   With £280,000 life cover, expect £360 annually. Record its QUO reference.
2. Reload saved quotes and open that reference. Check the proposed start, cover,
   payment frequency and premium. A user without breakdown access must receive
   no itemised calculation, including in the API response.
3. Duplicate an unchanged valid quote. Verify a distinct reference, the original
   price and expiry, and an unchanged source.
   Revise the copy to £300,000 within the same rate band. Expect £385 annually.
   The original £360 calculation should still be available in history.
4. Compare the saved scenarios and check the differing cover and premiums.
   Try selecting a fifth scenario. No comparison should contain more than four.
5. Create a full quote with two linked customers. Check the link from each
   customer's record. A broker outside the permitted scope must not be able to
   retrieve either customer's quote by guessing its reference.

## PAS-25 — Validity and conversion

1. Price a full quote with a controlled clock. With the default 30-day hold,
   a quote priced at noon UTC on 1 January expires at noon UTC on 31 January.
2. Publish a successor rate for the same proposed start. An unchanged valid
   revision retains its saved premium. At expiry, require repricing and keep
   the original revision available for inspection.
3. Check that a quick quote, an unaccepted full quote and an expired accepted
   quote cannot convert. Repricing requires fresh acceptance.
4. As staff or a broker with `quotes.calculate` and access to both linked lives,
   accept a current full quote and convert it. Reload and verify that exactly
   one application reference points back to the accepted revision, even if
   two requests arrive together.

M6 owns application processing after handoff. M9 owns PDF illustrations.
