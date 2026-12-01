import type { TournamentStatus } from "../../enums/TournamentStatus";
import type { GroupDto } from "../group/GroupDto";
import type { BracketDto } from "../brackets/BracketDto";
import type { TournamentConfigDto } from "../tournamentConfig/TournamentConfigDto";

export interface PublicTournamentDto {
  id: number;
  name: string;
  code: string;
  description?: string | null;
  status: TournamentStatus;
  startDate: string;
  totalMatches?: number;
  config?: TournamentConfigDto | null;
  groups: GroupDto[];
  brackets: BracketDto[];
}
