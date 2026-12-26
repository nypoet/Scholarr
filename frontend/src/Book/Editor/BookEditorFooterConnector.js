import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import * as commandNames from 'Commands/commandNames';
import { executeCommand } from 'Store/Actions/commandActions';
import createCommandExecutingSelector from 'Store/Selectors/createCommandExecutingSelector';
import BookEditorFooter from './BookEditorFooter';
import { moveOptions } from './moveWorks';

function createMapStateToProps() {
  return createSelector(
    (state, { bookIds }) => bookIds,
    (state) => state.books.items,
    (state) => state.authors.items,
    createCommandExecutingSelector(commandNames.MOVE_WORKS),
    (bookIds, books, researchers, isMoving) => {
      const selected = new Set(bookIds);
      const works = books.filter(({ id }) => selected.has(id));

      return {
        works,
        researchers,
        homes: moveOptions(works, researchers),
        isMoving
      };
    }
  );
}

const mapDispatchToProps = {
  executeCommand
};

export default connect(createMapStateToProps, mapDispatchToProps)(BookEditorFooter);
