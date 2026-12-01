import type { BracketDto } from "../dtos/brackets/BracketDto";
import type { UpdateBracketDto } from "../dtos/brackets/UpdateBracketDto";
import type { MatchDto } from "../dtos/match/MatchDto";
import { apiClient, publicApiClient } from "./apiClient";

export async function getMatchesByBracketId(
  bracketId: number,
): Promise<MatchDto[]> {
  const response = await publicApiClient.get<MatchDto[]>(
    `/api/brackets/${bracketId}/matches`,
  );
  return response.data ?? [];
}

export async function getBracketsByTournamentId(
  tournamentId: number,
): Promise<BracketDto[]> {
  const response = await apiClient.get<BracketDto[]>(
    `/api/brackets/tournament/${tournamentId}`,
  );
  return response.data ?? [];
}

export async function updateBracket(
  id: number,
  data: UpdateBracketDto,
): Promise<void> {
  await apiClient.put(`/api/brackets/${id}`, data);
}
