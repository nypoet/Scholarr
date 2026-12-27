import PropTypes from 'prop-types';
import React, { Component } from 'react';
import Link from 'Components/Link/Link';
import styles from './SelectResearcherRow.css';

class SelectResearcherRow extends Component {

  //
  // Listeners

  onPress = () => {
    this.props.onResearcherSelect(this.props.id);
  };

  //
  // Render

  render() {
    return (
      <Link
        className={styles.researcher}
        component="div"
        onPress={this.onPress}
      >
        {this.props.researcherName}
      </Link>
    );
  }
}

SelectResearcherRow.propTypes = {
  id: PropTypes.number.isRequired,
  researcherName: PropTypes.string.isRequired,
  onResearcherSelect: PropTypes.func.isRequired
};

export default SelectResearcherRow;
