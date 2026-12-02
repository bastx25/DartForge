import type { CreateTournamentPlayerDto } from "../dtos/tournamentPlayer/CreateTournamentPlayerDto";
import type { TournamentPlayerDto } from "../dtos/tournamentPlayer/TournamentPlayerDto";
import type { UpdateTournamentPlayerDto } from "../dtos/tournamentPlayer/UpdateTournamentPlayerDto";
import { apiClient } from "./apiClient";

export async function addTournamentPlayer(
  data: CreateTournamentPlayerDto,
): Promise<TournamentPlayerDto> {
  const response = await apiClient.post<TournamentPlayerDto>(
    "/api/tournamentplayers",
    data,
  );
  return response.data;
}

export async function updateTPlayer(
  id: number,
  data: UpdateTournamentPlayerDto,
): Promise<TournamentPlayerDto> {
  const response = await apiClient.put<TournamentPlayerDto>(
    `/api/tournamentplayers/${id}`,
    data,
  );
  return response.data;
}

export async function updateTPlayers(
  tplayers: TournamentPlayerDto[],
): Promise<TournamentPlayerDto[]> {
  const payload = tplayers.map((tp) => ({
    id: tp.id,
    groupId: tp.groupId,
    isQualifiedForKnockout: tp.isQualifiedForKnockout,
  }));

  const response = await apiClient.put<TournamentPlayerDto[]>(
    `/api/tournamentplayers`,
    payload,
  );
  return response.data;
}

export async function removeTournamentPlayer(id: number): Promise<void> {
  await apiClient.delete(`/api/tournamentplayers/${id}`);
}
