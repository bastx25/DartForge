import type { CreateTournamentDto } from "../dtos/tournament/CreateTournamentDto";
import type {
  TournamentDetailDto,
  TournamentDto,
} from "../dtos/tournament/TournamentDto";
import type { UpdateTournamentDto } from "../dtos/tournament/UpdateTournamentDto";
import type { GenerateGroupsDto } from "../dtos/matchMaker/GenerateGroupDto";
import type { GroupDto } from "../dtos/group/GroupDto";
import type { BracketDto } from "../dtos/brackets/BracketDto";
import type { CreateTournamentConfigDto } from "../dtos/tournamentConfig/CreateTournamentConfigDto";
import type { TournamentConfigDto } from "../dtos/tournamentConfig/TournamentConfigDto";
import type { TournamentPlayerDto } from "../dtos/tournamentPlayer/TournamentPlayerDto";
import type { ManualGroupSetupDto } from "../dtos/matchMaker/ManualGroupDto";
import { apiClient } from "./apiClient";

export async function createTournament(
  data: CreateTournamentDto,
): Promise<TournamentDto> {
  const response = await apiClient.post<TournamentDto>("/api/tournaments", data);
  return response.data;
}

export async function updateTournament(
  id: number,
  data: UpdateTournamentDto,
): Promise<TournamentDto> {
  const response = await apiClient.put<TournamentDto>(
    `/api/tournaments/${id}`,
    data,
  );
  return response.data;
}

export async function getTournaments(): Promise<TournamentDto[]> {
  const response = await apiClient.get<TournamentDto[]>("/api/tournaments");
  return response.data;
}

export async function generateKnockout(
  id: number,
  data: GenerateGroupsDto,
): Promise<void> {
  await apiClient.post(`/api/tournaments/${id}/generate-knockout`, data);
}

export async function generateGroups(
  id: number,
  data: GenerateGroupsDto,
): Promise<void> {
  await apiClient.post(`/api/tournaments/${id}/generate-groups`, data);
}

export async function getTournament(id: number): Promise<TournamentDetailDto> {
  const response = await apiClient.get<TournamentDetailDto>(
    `/api/tournaments/${id}`,
  );
  return response.data;
}

export async function getTPlayers(id: number): Promise<TournamentPlayerDto[]> {
  const response = await apiClient.get<TournamentPlayerDto[]>(
    `/api/tournaments/${id}/players`,
  );
  return response.data;
}

export async function deleteTournament(id: number): Promise<void> {
  await apiClient.delete(`/api/tournaments/${id}`);
}

export async function getGroupsByTournamentId(
  tournamentId: number,
): Promise<GroupDto[]> {
  const response = await apiClient.get<GroupDto[]>(
    `/api/tournaments/${tournamentId}/groups`,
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

export async function getTConfigsByTournamentId(
  tournamentId: number,
): Promise<TournamentConfigDto[]> {
  const response = await apiClient.get<TournamentConfigDto[]>(
    `/api/tournaments/${tournamentId}/configs`,
  );
  return response.data ?? [];
}

export async function addTournamentConfig(
  tournamentId: number,
  data: CreateTournamentConfigDto,
): Promise<TournamentConfigDto> {
  const response = await apiClient.post<TournamentConfigDto>(
    `/api/tournaments/${tournamentId}/configs`,
    data,
  );
  return response.data;
}

export async function saveManualGroups(
  id: number,
  data: ManualGroupSetupDto,
): Promise<void> {
  await apiClient.post(`/api/tournaments/${id}/manual-groups`, data);
}
