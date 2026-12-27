import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createResearcherSelector from 'Store/Selectors/createResearcherSelector';
import createTagsSelector from 'Store/Selectors/createTagsSelector';
import ResearcherTags from './ResearcherTags';

function createMapStateToProps() {
  return createSelector(
    createResearcherSelector(),
    createTagsSelector(),
    (researcher, tagList) => {
      const tags = researcher.tags
        .map((tagId) => tagList.find((tag) => tag.id === tagId))
        .filter((tag) => !!tag)
        .map((tag) => tag.label)
        .sort((a, b) => a.localeCompare(b));

      return {
        tags
      };
    }
  );
}

export default connect(createMapStateToProps)(ResearcherTags);
