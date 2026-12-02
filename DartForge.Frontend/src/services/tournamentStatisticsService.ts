import type {
  BracketStatisticsDto,
  GroupStatisticsDto,
  TournamentStatisticsDto,
} from "../dtos/statistics/TournamentStatisticsDto";
import { apiClient } from "./apiClient";

export async function getTournamentStatistics(
  tournamentId: number,
  signal?: AbortSignal,
): Promise<TournamentStatisticsDto> {
  const response = await apiClient.get<TournamentStatisticsDto>(
    `/api/tournaments/${tournamentId}/statistics`,
    { signal },
  );
  return response.data;
}

export async function getGroupStatistics(
  tournamentId: number,
  groupId: number,
  signal?: AbortSignal,
): Promise<GroupStatisticsDto> {
  const response = await apiClient.get<GroupStatisticsDto>(
    `/api/tournaments/${tournamentId}/statistics/groups/${groupId}`,
    { signal },
  );
  return response.data;
}

export async function getBracketStatistics(
  tournamentId: number,
  bracketId: number,
  signal?: AbortSignal,
): Promise<BracketStatisticsDto> {
  const response = await apiClient.get<BracketStatisticsDto>(
    `/api/tournaments/${tournamentId}/statistics/brackets/${bracketId}`,
    { signal },
  );
  return response.data;
}
