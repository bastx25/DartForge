import z from "zod";
import { TournamentStatus } from "../../enums/TournamentStatus";
import { createTournamentConfigDtoSchema } from "../tournamentConfig/CreateTournamentConfigDto";

export const createTournamentDtoSchema = z.object({
  locationId: z.number().int().min(1, "Bitte einen Austragungsort auswählen."),
  name: z
    .string()
    .trim()
    .min(1, "Bitte einen Turniernamen eingeben.")
    .max(100, "Der Turniername darf maximal 100 Zeichen lang sein."),
  description: z.string().max(1000).nullable(),
  status: z.enum(TournamentStatus),
  startDate: z.string().min(1, "Bitte ein Startdatum und eine Startzeit auswählen."),
  config: createTournamentConfigDtoSchema.optional(),
});

export type CreateTournamentDto = z.infer<typeof createTournamentDtoSchema>;
