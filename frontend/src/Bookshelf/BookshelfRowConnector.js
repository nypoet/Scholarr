import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { isWorkOf } from 'Book/workAuthors';
import { toggleAuthorMonitored } from 'Store/Actions/authorActions';
import { toggleBooksMonitored } from 'Store/Actions/bookActions';
import createAuthorSelector from 'Store/Selectors/createAuthorSelector';
import BookshelfRow from './BookshelfRow';

function createMapStateToProps() {
  return createSelector(
    createAuthorSelector(),
    (state) => state.books.items,
    (author, books) => {
      const booksInAuthor = books.filter((book) => isWorkOf(book, author));
      const sortedBooks = _.orderBy(booksInAuthor, 'releaseDate', 'desc');

      return {
        ...author,
        authorId: author.id,
        authorName: author.authorName,
        monitored: author.monitored,
        status: author.status,
        isSaving: author.isSaving,
        books: sortedBooks
      };
    }
  );
}

const mapDispatchToProps = {
  toggleAuthorMonitored,
  toggleBooksMonitored
};

class BookshelfRowConnector extends Component {

  //
  // Listeners

  onAuthorMonitoredPress = () => {
    const {
      authorId,
      monitored
    } = this.props;

    this.props.toggleAuthorMonitored({
      authorId,
      monitored: !monitored
    });
  };

  onBookMonitoredPress = (bookId, monitored) => {
    const bookIds = [bookId];
    this.props.toggleBooksMonitored({
      bookIds,
      monitored
    });
  };

  //
  // Render

  render() {
    return (
      <BookshelfRow
        {...this.props}
        onAuthorMonitoredPress={this.onAuthorMonitoredPress}
        onBookMonitoredPress={this.onBookMonitoredPress}
      />
    );
  }
}

BookshelfRowConnector.propTypes = {
  authorId: PropTypes.number.isRequired,
  monitored: PropTypes.bool.isRequired,
  toggleAuthorMonitored: PropTypes.func.isRequired,
  toggleBooksMonitored: PropTypes.func.isRequired
};

export default connect(createMapStateToProps, mapDispatchToProps)(BookshelfRowConnector);
