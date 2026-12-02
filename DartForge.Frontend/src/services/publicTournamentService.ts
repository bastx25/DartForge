import type { PublicTournamentDto } from "../dtos/public/PublicTournamentDto";
import type { TournamentDto } from "../dtos/tournament/TournamentDto";
import type { MatchDto } from "../dtos/match/MatchDto";
import type { GroupStandingsDto } from "../dtos/group/GroupStandingsDto";
import { publicApiClient } from "./apiClient";

export async function getPublicTournamentByCode(
  code: string,
): Promise<PublicTournamentDto> {
  const normalized = code.trim().toUpperCase();
  const response = await publicApiClient.get<PublicTournamentDto>(
    `/api/public/tournaments/${normalized}`,
  );
  return response.data;
}

export async function getPublicTournamentById(
  id: number,
): Promise<PublicTournamentDto> {
  const response = await publicApiClient.get<PublicTournamentDto>(
    `/api/public/tournaments/by-id/${id}`,
  );
  return response.data;
}

export async function getActivePublicTournaments(): Promise<TournamentDto[]> {
  const response = await publicApiClient.get<TournamentDto[]>(
    "/api/public/tournaments/active",
  );
  return response.data;
}

export async function getPublicGroupMatches(
  code: string,
  groupId: number,
): Promise<MatchDto[]> {
  const normalized = code.trim().toUpperCase();
  const response = await publicApiClient.get<MatchDto[]>(
    `/api/public/tournaments/${normalized}/groups/${groupId}/matches`,
  );
  return response.data ?? [];
}

export async function getPublicGroupStandings(
  code: string,
  groupId: number,
): Promise<GroupStandingsDto> {
  const normalized = code.trim().toUpperCase();
  const response = await publicApiClient.get<GroupStandingsDto>(
    `/api/public/tournaments/${normalized}/groups/${groupId}/standings`,
  );
  return response.data;
}

export async function getPublicBracketMatches(
  code: string,
  bracketId: number,
): Promise<MatchDto[]> {
  const normalized = code.trim().toUpperCase();
  const response = await publicApiClient.get<MatchDto[]>(
    `/api/public/tournaments/${normalized}/brackets/${bracketId}/matches`,
  );
  return response.data ?? [];
}
