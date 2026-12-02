import z from "zod";
import { MatchStatus } from "../../enums/MatchStatus";

export const updateMatchDtoSchema = z.object({
  boardId: z.number().int().nullable(),
  bracketId: z.number().int().nullable(),
  groupId: z.number().int().nullable(),
  status: z.enum(MatchStatus),
  plannedStart: z.iso.datetime({ offset: true }).nullable(),
  plannedEnd: z.iso.datetime({ offset: true }).nullable(),
  actualStart: z.iso.datetime({ offset: true }).nullable(),
  actualEnd: z.iso.datetime({ offset: true }).nullable(),
});

export type UpdateMatchDto = z.infer<typeof updateMatchDtoSchema>;
