// Keep these explicit values aligned with QuoteCodes.cs and QuoteHistoryContracts.cs.
export enum QuoteStatus {
  Calculated = 1,
  Accepted = 2,
  Converted = 3,
  Expired = 4,
  Superseded = 5,
}

export enum QuoteCommand {
  Duplicate = 1,
  Accept = 2,
  Convert = 3,
  Reprice = 4,
  Revise = 5,
}

// Revisions require a complete form. The other commands carry no quote inputs.
export type SimpleCommand = Exclude<QuoteCommand, QuoteCommand.Revise>
export const statuses = Object.values(QuoteStatus).filter((value) => typeof value === 'number')

export function commandRoute(command: QuoteCommand) {
  return QuoteCommand[command].toLowerCase()
}
