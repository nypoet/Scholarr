import PropTypes from 'prop-types';
import React from 'react';
import Icon from 'Components/Icon';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import { icons, kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './HistoryEventTypeCell.css';

function getIconName(eventType) {
  switch (eventType) {
    case 'grabbed':
      return icons.DOWNLOADING;
    case 'researcherFolderImported':
      return icons.DRIVE;
    case 'workFileImported':
      return icons.DOWNLOADED;
    case 'downloadFailed':
      return icons.DOWNLOADING;
    case 'workFileDeleted':
      return icons.DELETE;
    case 'workFileRenamed':
      return icons.ORGANIZE;
    case 'pdfDetailsWritten':
      return icons.TAGS;
    case 'pdfDetailsRemoved':
      return icons.RESTORE;
    case 'workImportIncomplete':
      return icons.DOWNLOADED;
    case 'downloadIgnored':
      return icons.IGNORE;
    default:
      return icons.UNKNOWN;
  }
}

function getIconKind(eventType) {
  switch (eventType) {
    case 'downloadFailed':
      return kinds.DANGER;
    case 'workImportIncomplete':
      return kinds.WARNING;
    default:
      return kinds.DEFAULT;
  }
}

function getTooltip(eventType, data) {
  switch (eventType) {
    case 'grabbed':
      return translate('WorkGrabbedHistoryTooltip', { indexer: data.indexer, downloadClient: data.downloadClient });
    case 'researcherFolderImported':
      return translate('WorkImportedFromResearcherFolderTooltip');
    case 'workFileImported':
      return translate('WorkDownloadedTooltip');
    case 'downloadFailed':
      return translate('WorkDownloadFailedTooltip');
    case 'workFileDeleted':
      return translate('WorkFileDeletedTooltip');
    case 'workFileRenamed':
      return translate('WorkFileRenamedTooltip');
    case 'pdfDetailsWritten':
      return translate('PdfDetailsWrittenTooltip');
    case 'pdfDetailsRemoved':
      return translate('PdfDetailsRemovedTooltip');
    case 'workImportIncomplete':
      return 'Files downloaded but not all could be imported';
    case 'downloadIgnored':
      return translate('WorkDownloadIgnored');
    default:
      return 'Unknown event';
  }
}

function HistoryEventTypeCell({ eventType, data }) {
  const iconName = getIconName(eventType);
  const iconKind = getIconKind(eventType);
  const tooltip = getTooltip(eventType, data);

  return (
    <TableRowCell
      className={styles.cell}
      title={tooltip}
    >
      <Icon
        name={iconName}
        kind={iconKind}
      />
    </TableRowCell>
  );
}

HistoryEventTypeCell.propTypes = {
  eventType: PropTypes.string.isRequired,
  data: PropTypes.object
};

HistoryEventTypeCell.defaultProps = {
  data: {}
};

export default HistoryEventTypeCell;
