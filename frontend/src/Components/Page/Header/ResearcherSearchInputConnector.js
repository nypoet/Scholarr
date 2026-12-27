import { push } from 'connected-react-router';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createAllResearcherSelector from 'Store/Selectors/createAllResearchersSelector';
import createDeepEqualSelector from 'Store/Selectors/createDeepEqualSelector';
import createTagsSelector from 'Store/Selectors/createTagsSelector';
import ResearcherSearchInput from './ResearcherSearchInput';

function createCleanResearcherSelector() {
  return createSelector(
    createAllResearcherSelector(),
    createTagsSelector(),
    (allResearchers, allTags) => {
      return allResearchers.map((researcher) => {
        const {
          researcherName,
          sortName,
          images,
          titleSlug,
          tags = []
        } = researcher;

        return {
          type: 'researcher',
          name: researcherName,
          sortName,
          titleSlug,
          images,
          firstCharacter: researcherName.charAt(0).toLowerCase(),
          tags: tags.reduce((acc, id) => {
            const matchingTag = allTags.find((tag) => tag.id === id);

            if (matchingTag) {
              acc.push(matchingTag);
            }

            return acc;
          }, [])
        };
      });
    }
  );
}

function createCleanWorkSelector() {
  return createSelector(
    (state) => state.works.items,
    (allWorks) => {
      return allWorks.map((work) => {
        const {
          title,
          images,
          titleSlug,
          venueName
        } = work;

        return {
          type: 'work',
          name: title,
          title,
          venueName,
          sortName: title,
          titleSlug,
          images,
          firstCharacter: title.charAt(0).toLowerCase(),
          tags: []
        };
      });
    }
  );
}

function createMapStateToProps() {
  return createDeepEqualSelector(
    createCleanResearcherSelector(),
    createCleanWorkSelector(),
    (researchers, works) => {
      const items = [
        ...researchers,
        ...works
      ];
      return {
        items
      };
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onGoToResearcher(titleSlug) {
      dispatch(push(`${window.Scholarr.urlBase}/researcher/${titleSlug}`));
    },

    onGoToWork(titleSlug) {
      dispatch(push(`${window.Scholarr.urlBase}/work/${titleSlug}`));
    },

    onGoToAddNewResearcher(query) {
      dispatch(push(`${window.Scholarr.urlBase}/add/search?term=${encodeURIComponent(query)}`));
    }
  };
}

export default connect(createMapStateToProps, createMapDispatchToProps)(ResearcherSearchInput);
