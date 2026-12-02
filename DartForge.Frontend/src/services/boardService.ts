import type { BoardDto } from "../dtos/board/BoardDto";
import type { CreateBoardDto } from "../dtos/board/CreateBoardDto";
import type { UpdateBoardDto } from "../dtos/board/UpdateBoardDto";
import { apiClient } from "./apiClient";

export async function getBoards(): Promise<BoardDto[]> {
  const response = await apiClient.get<BoardDto[]>(`/api/boards`);
  return response.data;
}

export async function getBoard(boardId: number): Promise<BoardDto | null> {
  const response = await apiClient.get<BoardDto>(`/api/boards/${boardId}`);
  return response.data;
}

export async function createBoard(data: CreateBoardDto): Promise<BoardDto> {
  const response = await apiClient.post<BoardDto>("/api/boards", data);
  return response.data;
}

export async function deleteBoard(id: number): Promise<void> {
  await apiClient.delete(`/api/boards/${id}`);
}

export async function updateBoard(
  id: number,
  data: UpdateBoardDto,
): Promise<BoardDto> {
  const response = await apiClient.put<BoardDto>(`/api/boards/${id}`, data);
  return response.data;
}
