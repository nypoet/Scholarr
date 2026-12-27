import ModelBase from 'App/ModelBase';

export type ResearcherStatus = 'continuing' | 'ended';

interface Researcher extends ModelBase {
  added: string;
  genres: string[];
  monitored: boolean;
  overview: string;
  path: string;
  qualityProfileId: number;
  metadataProfileId: number;
  rootFolderPath: string;
  sortName: string;
  status: ResearcherStatus;
  tags: number[];
  researcherName: string;
  isSaving?: boolean;
}

export default Researcher;
