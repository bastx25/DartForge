import z from "zod";
import { MatchStatus } from "../../enums/MatchStatus";
import { matchParticipantDtoSchema } from "../matchParticipant/MatchParticipantDto";

export const boardMatchDtoSchema = z.object({
  matchId: z.number(),
  bracketId: z.number().nullable().optional(),
  bracketName: z.string().nullable().optional(),
  groupId: z.number().nullable().optional(),
  groupName: z.string().nullable().optional(),
  tournamentName: z.string().nullable().optional(),
  plannedStart: z.iso.datetime({ offset: true }).nullable(),
  actualStart: z.iso.datetime({ offset: true }).nullable(),
  status: z.enum(MatchStatus),
  participants: z.array(matchParticipantDtoSchema),
});

export type BoardMatchDto = z.infer<typeof boardMatchDtoSchema>;
