import type { BoardDto } from "../dtos/board/BoardDto";
import type { BoardMatchDto } from "../dtos/board/BoardMatchDto";
import type { FinishBoardMatchDto } from "../dtos/board/FinishBoardMatchDto";
import type { PublicBoardDto } from "../dtos/board/PublicBoardDto";
import { publicApiClient } from "./apiClient";

export async function getPublicBoards(): Promise<PublicBoardDto[]> {
  const response = await publicApiClient.get<PublicBoardDto[]>(
    `/api/board-access/boards`,
  );
  return response.data;
}

export async function getBoardForAccess(boardId: number): Promise<BoardDto> {
  const response = await publicApiClient.get<BoardDto>(
    `/api/board-access/boards/${boardId}`,
  );
  return response.data;
}

export async function getBoardMatches(
  boardId: number,
): Promise<BoardMatchDto[]> {
  const response = await publicApiClient.get<BoardMatchDto[]>(
    `/api/board-access/boards/${boardId}/matches`,
  );
  return response.data;
}

export async function startBoardMatch(
  boardId: number,
  matchId: number,
): Promise<BoardMatchDto> {
  const response = await publicApiClient.post<BoardMatchDto>(
    `/api/board-access/boards/${boardId}/matches/${matchId}/start`,
  );
  return response.data;
}

export async function finishBoardMatch(
  boardId: number,
  matchId: number,
  data: FinishBoardMatchDto,
): Promise<BoardMatchDto> {
  const response = await publicApiClient.post<BoardMatchDto>(
    `/api/board-access/boards/${boardId}/matches/${matchId}/finish`,
    data,
  );
  return response.data;
}
