import type { PlayerDto } from "../dtos/player/PlayerDto";
import type { UpdatePlayerDto } from "../dtos/player/UpdatePlayerDto";
import type { CreatePlayerDto } from "../dtos/player/CreatePlayerDto";
import { apiClient } from "./apiClient";

export async function getPlayers(): Promise<PlayerDto[]> {
  const response = await apiClient.get<PlayerDto[]>("/api/players");
  return response.data;
}

export async function deletePlayer(id: number): Promise<void> {
  await apiClient.delete(`/api/players/${id}`);
}

export async function updatePlayer(
  id: number,
  data: UpdatePlayerDto,
): Promise<PlayerDto> {
  const response = await apiClient.put<PlayerDto>(`/api/players/${id}`, data);
  return response.data;
}

export async function createPlayer(data: CreatePlayerDto): Promise<PlayerDto> {
  const response = await apiClient.post<PlayerDto>(`/api/players`, data);
  return response.data;
}
