export enum BracketStatus {
  Scheduled = 1,
  InProgress = 2,
  Completed = 3,
}

export function bracketStatusLabel(status: BracketStatus) {
  switch (status) {
    case BracketStatus.InProgress:
      return "Läuft";
    case BracketStatus.Completed:
      return "Abgeschlossen";
    default:
      return "Geplant";
  }
}
