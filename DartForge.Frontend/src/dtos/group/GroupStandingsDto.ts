export interface GroupStandingEntryDto {
  rank: number;
  tournamentPlayerId: number;
  playerId: number;
  playerName: string;
  nickname: string | null;
  matchesPlayed: number;
  openMatches: number;
  wins: number;
  losses: number;
  winRate: number;
  legsWon: number;
  legsLost: number;
  legDifference: number;
  isQualifiedForKnockout: boolean;
  isTiedAtCutoff: boolean;
  resolvedViaTiebreaker: boolean;
}

export interface GroupStandingsDto {
  groupId: number;
  tournamentId: number;
  groupName: string;
  sequence: number;
  qualifiersPerGroup: number;
  isTiebreaker: boolean;
  sourceGroupId: number | null;
  sourceGroupName: string | null;

  totalMatches: number;
  completedMatches: number;
  openMatches: number;
  hasOpenRegularMatches: boolean;
  tiebreakerRequired: boolean;
  hasPendingTiebreaker: boolean;
  tiebreakerStatusLabel: string | null;
  tiebreakerGroupIds: number[];

  standings: GroupStandingEntryDto[];
}
