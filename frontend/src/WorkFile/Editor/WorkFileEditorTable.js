import React from 'react';
import WorkFileEditorTableContentConnector from './WorkFileEditorTableContentConnector';
import styles from './WorkFileEditorTable.css';

function WorkFileEditorTable(props) {
  const {
    ...otherProps
  } = props;

  return (
    <div className={styles.container}>
      <WorkFileEditorTableContentConnector
        {...otherProps}
      />
    </div>
  );
}

export default WorkFileEditorTable;
