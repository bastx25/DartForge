import z from "zod";
import { MatchStatus } from "../../enums/MatchStatus";

export const createMatchDtoSchema = z.object({
  boardId: z.number().int().nullable(),
  bracketId: z.number().int().nullable(),
  groupId: z.number().int().nullable(),
  status: z.enum(MatchStatus),
  plannedStart: z.iso.datetime({ offset: true }).nullable(),
  plannedEnd: z.iso.datetime({ offset: true }).nullable(),
});

export type CreateMatchDto = z.infer<typeof createMatchDtoSchema>;
