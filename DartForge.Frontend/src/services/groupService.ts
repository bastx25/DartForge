import type { MatchDto } from "../dtos/match/MatchDto";
import { publicApiClient } from "./apiClient";

export async function getMatchesByGroupId(
  groupId: number,
): Promise<MatchDto[]> {
  const response = await publicApiClient.get<MatchDto[]>(
    `/api/groups/${groupId}/matches`,
  );
  return response.data ?? [];
}
