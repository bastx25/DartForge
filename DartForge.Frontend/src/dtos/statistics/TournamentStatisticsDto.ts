import type { BracketStatus } from "../../enums/BracketStatus";
import type { TournamentMode } from "../../enums/TournamentMode";
import type { TournamentStatus } from "../../enums/TournamentStatus";

export interface StatisticsOverviewDto {
  tournamentId: number;
  tournamentName: string;
  tournamentStatus: TournamentStatus;
  mode: TournamentMode | null;
  startDate: string;

  totalPlayers: number;
  qualifiedPlayers: number;
  totalGroups: number;
  tiebreakerGroups: number;
  totalBrackets: number;

  totalMatches: number;
  completedMatches: number;
  openMatches: number;
  notStartedMatches: number;
  inProgressMatches: number;
  cancelledMatches: number;
  byeMatches: number;
  matchesWithoutBoard: number;

  groupMatchesTotal: number;
  groupMatchesCompleted: number;
  bracketMatchesTotal: number;
  bracketMatchesCompleted: number;

  progressPercentage: number;
}

export interface PlayerStatisticsDto {
  tournamentPlayerId: number;
  playerId: number;
  playerName: string;
  nickname: string | null;
  groupId: number | null;
  groupName: string | null;
  isQualifiedForKnockout: boolean;

  matchesPlayed: number;
  openMatches: number;
  wins: number;
  losses: number;
  byes: number;
  winRate: number;

  legsWon: number;
  legsLost: number;
  legDifference: number;
  averageLegsWonPerMatch: number;
}

export interface ScoreDistributionDto {
  scoreLabel: string;
  winnerScore: number;
  loserScore: number;
  count: number;
  percentage: number;
}

export interface ResultStatisticsDto {
  completedMatches: number;
  totalWins: number;
  totalLosses: number;
  winLossRatio: number | null;
  totalLegsPlayed: number;
  averageLegsPerMatch: number;
  highestWinningScore: number | null;
  highestTotalLegsInMatch: number | null;
  cleanSweeps: number;
  closeMatches: number;
  averageMatchDurationMinutes: number | null;
  scoreDistributions: ScoreDistributionDto[];
}

export interface StatisticsGroupOptionDto {
  id: number;
  name: string;
  sequence: number;
  qualifiersPerGroup: number;
  isTiebreaker: boolean;
  sourceGroupId: number | null;
  sourceGroupName: string | null;
}

export interface StatisticsBracketOptionDto {
  id: number;
  name: string;
  sequence: number;
  status: BracketStatus;
  plannedStart: string;
  plannedEnd: string | null;
}

export interface TournamentStatisticsDto {
  overview: StatisticsOverviewDto;
  mostWinsPlayers: PlayerStatisticsDto[];
  mostLossesPlayers: PlayerStatisticsDto[];
  players: PlayerStatisticsDto[];
  results: ResultStatisticsDto;
  groups: StatisticsGroupOptionDto[];
  brackets: StatisticsBracketOptionDto[];
}

export interface GroupStandingRowDto {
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

export interface GroupStatisticsDto {
  groupId: number;
  tournamentId: number;
  tournamentName: string;
  groupName: string;
  sequence: number;
  qualifiersPerGroup: number;
  isTiebreaker: boolean;
  sourceGroupId: number | null;
  sourceGroupName: string | null;
  hasOpenRegularMatches: boolean;
  tiebreakerRequired: boolean;
  hasPendingTiebreaker: boolean;
  tiebreakerStatusLabel: string | null;

  playerCount: number;
  totalMatches: number;
  completedMatches: number;
  openMatches: number;
  notStartedMatches: number;
  inProgressMatches: number;
  cancelledMatches: number;
  byeMatches: number;
  matchesWithoutBoard: number;
  progressPercentage: number;

  totalLegsPlayed: number;
  averageLegsPerMatch: number;

  standings: GroupStandingRowDto[];
  topPlayers: GroupStandingRowDto[];
  qualifiedPlayers: GroupStandingRowDto[];
}

export interface BracketStatisticsDto {
  bracketId: number;
  tournamentId: number;
  tournamentName: string;
  bracketName: string;
  sequence: number;
  status: BracketStatus;
  plannedStart: string;
  plannedEnd: string | null;

  participantCount: number;
  expectedSlots: number;
  openParticipantSlots: number;

  totalMatches: number;
  totalEncounters: number;
  completedMatches: number;
  openMatches: number;
  notStartedMatches: number;
  inProgressMatches: number;
  cancelledMatches: number;
  byeMatches: number;
  matchesWithoutBoard: number;
  waitingForOpponentsMatches: number;
  readyToPlayMatches: number;

  decidedEncounters: number;
  pendingEncounters: number;
  progressPercentage: number;

  isFinalBracket: boolean;
  hasNextBracket: boolean;
  nextBracketName: string | null;
  advancingWinnersCount: number;
  advancedToNextBracketCount: number;

  winner: PlayerStatisticsDto | null;
  topWinners: PlayerStatisticsDto[];
  players: PlayerStatisticsDto[];
}
