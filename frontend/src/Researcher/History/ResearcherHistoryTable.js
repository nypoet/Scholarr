import React from 'react';
import ResearcherHistoryContentConnector from 'Researcher/History/ResearcherHistoryContentConnector';
import ResearcherHistoryTableContent from 'Researcher/History/ResearcherHistoryTableContent';
import styles from './ResearcherHistoryTable.css';

function ResearcherHistoryTable(props) {
  const {
    ...otherProps
  } = props;

  return (
    <div className={styles.container}>
      <ResearcherHistoryContentConnector
        component={ResearcherHistoryTableContent}
        {...otherProps}
      />
    </div>
  );
}

ResearcherHistoryTable.propTypes = {
};

export default ResearcherHistoryTable;
