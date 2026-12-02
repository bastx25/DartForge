import z from "zod";
import { TournamentStatus } from "../../enums/TournamentStatus";

export const updateTournamentDtoSchema = z.object({
  locationId: z.number().int().min(1, "Bitte einen Austragungsort auswählen."),
  name: z
    .string()
    .trim()
    .min(1, "Bitte einen Turniernamen eingeben.")
    .max(100, "Der Turniername darf maximal 100 Zeichen lang sein."),
  description: z.string().max(1000).nullable(),
  status: z.enum(TournamentStatus),
  startDate: z.string().min(1, "Bitte ein Startdatum auswählen."),
});

export type UpdateTournamentDto = z.infer<typeof updateTournamentDtoSchema>;
