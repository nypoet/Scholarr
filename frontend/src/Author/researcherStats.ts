import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';

// What OpenAlex says about a researcher (#59). The numbers cover all of their papers, not only
// the ones in the library, and are missing until the first refresh.

export interface ResearcherStatsSource {
  citationCount?: number | null;
  hIndex?: number | null;
  i10Index?: number | null;
  disambiguation?: string | null;
}

export interface ResearcherStatsSettings {
  showResearcherCitations?: boolean;
  showResearcherHIndex?: boolean;
  showResearcherI10Index?: boolean;
  showResearcherInstitution?: boolean;
}

// The switch for each stat, by the field it shows. Settings > UI and the options of the poster and
// overview cards use the same names.
export const researcherStatSwitches = {
  citationCount: 'showResearcherCitations',
  hIndex: 'showResearcherHIndex',
  i10Index: 'showResearcherI10Index',
  disambiguation: 'showResearcherInstitution',
} as const;

// A card also shows the stat the list is sorted by, even when it is switched off
export function statsForCard(
  options: ResearcherStatsSettings,
  sortKey?: string
): ResearcherStatsSettings {
  const settings: ResearcherStatsSettings = {};

  Object.entries(researcherStatSwitches).forEach(([field, name]) => {
    settings[name] = !!options[name] || field === sortKey;
  });

  return settings;
}

export interface ResearcherStat {
  name: string;
  text: string;
  hint: string;
  icon: object;
}

function researcherStats(
  researcher: ResearcherStatsSource,
  settings: ResearcherStatsSettings
): ResearcherStat[] {
  const { citationCount, hIndex, i10Index, disambiguation } = researcher;
  const stats: ResearcherStat[] = [];

  if (settings.showResearcherCitations && citationCount != null) {
    stats.push({
      name: 'citationCount',
      text: translate(
        citationCount === 1 ? 'CitationCountOne' : 'CitationCountMany',
        { count: citationCount.toLocaleString() }
      ),
      hint: translate('ResearcherCitationsHint'),
      icon: icons.QUOTE,
    });
  }

  if (settings.showResearcherHIndex && hIndex != null) {
    stats.push({
      name: 'hIndex',
      text: translate('HIndexCount', { count: hIndex.toLocaleString() }),
      hint: translate('ResearcherHIndexHint'),
      icon: icons.QUOTE,
    });
  }

  if (settings.showResearcherI10Index && i10Index != null) {
    stats.push({
      name: 'i10Index',
      text: translate('I10IndexCount', { count: i10Index.toLocaleString() }),
      hint: translate('ResearcherI10IndexHint'),
      icon: icons.QUOTE,
    });
  }

  if (settings.showResearcherInstitution && disambiguation) {
    stats.push({
      name: 'disambiguation',
      text: disambiguation,
      hint: translate('ResearcherInstitutionHint'),
      icon: icons.INSTITUTION,
    });
  }

  return stats;
}

export default researcherStats;
