import _ from 'lodash';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createAllResearcherSelector from 'Store/Selectors/createAllResearchersSelector';
import createTagsSelector from 'Store/Selectors/createTagsSelector';
import TagsModalContent from './TagsModalContent';

function createMapStateToProps() {
  return createSelector(
    (state, { researcherIds }) => researcherIds,
    createAllResearcherSelector(),
    createTagsSelector(),
    (researcherIds, allResearchers, tagList) => {
      const researcher = _.intersectionWith(allResearchers, researcherIds, (s, id) => {
        return s.id === id;
      });

      const researcherTags = _.uniq(_.concat(..._.map(researcher, 'tags')));

      return {
        researcherTags,
        tagList
      };
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onAction() {
      // Do something
    }
  };
}

export default connect(createMapStateToProps, createMapDispatchToProps)(TagsModalContent);
