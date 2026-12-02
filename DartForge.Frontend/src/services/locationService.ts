import type { CreateLocationDto } from "../dtos/location/CreateLocationDto";
import type { LocationDto } from "../dtos/location/LocationDto";
import type { UpdateLocationDto } from "../dtos/location/UpdateLocationDto";
import { apiClient } from "./apiClient";

export async function getLocations(): Promise<LocationDto[]> {
  const response = await apiClient.get<LocationDto[]>("/api/locations");
  return response.data;
}

export async function deleteLocation(id: number): Promise<void> {
  await apiClient.delete(`/api/locations/${id}`);
}

export async function updateLocation(
  id: number,
  data: UpdateLocationDto,
): Promise<LocationDto> {
  const response = await apiClient.put<LocationDto>(`/api/locations/${id}`, data);
  return response.data;
}

export async function createLocation(
  data: CreateLocationDto,
): Promise<LocationDto> {
  const response = await apiClient.post<LocationDto>(`/api/locations`, data);
  return response.data;
}
