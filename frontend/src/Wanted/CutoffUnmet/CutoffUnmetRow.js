import PropTypes from 'prop-types';
import React from 'react';
import RelativeDateCellConnector from 'Components/Table/Cells/RelativeDateCellConnector';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableSelectCell from 'Components/Table/Cells/TableSelectCell';
import TableRow from 'Components/Table/TableRow';
import ResearcherNameLink from 'Researcher/ResearcherNameLink';
import workEntities from 'Work/workEntities';
import WorkSearchCellConnector from 'Work/WorkSearchCellConnector';
import WorkTitleLink from 'Work/WorkTitleLink';

function CutoffUnmetRow(props) {
  const {
    id,
    researcher,
    releaseDate,
    titleSlug,
    title,
    lastSearchTime,
    disambiguation,
    isSelected,
    columns,
    onSelectedChange
  } = props;

  if (!researcher) {
    return null;
  }

  return (
    <TableRow>
      <TableSelectCell
        id={id}
        isSelected={isSelected}
        onSelectedChange={onSelectedChange}
      />

      {
        columns.map((column) => {
          const {
            name,
            isVisible
          } = column;

          if (!isVisible) {
            return null;
          }

          if (name === 'researcherMetadata.sortName') {
            return (
              <TableRowCell key={name}>
                <ResearcherNameLink
                  titleSlug={researcher.titleSlug}
                  researcherName={researcher.researcherName}
                />
              </TableRowCell>
            );
          }

          if (name === 'works.title') {
            return (
              <TableRowCell key={name}>
                <WorkTitleLink
                  titleSlug={titleSlug}
                  title={title}
                  disambiguation={disambiguation}
                />
              </TableRowCell>
            );
          }

          if (name === 'works.lastSearchTime') {
            return (
              <RelativeDateCellConnector
                key={name}
                date={lastSearchTime}
              />
            );
          }

          if (name === 'releaseDate') {
            return (
              <RelativeDateCellConnector
                key={name}
                date={releaseDate}
              />
            );
          }

          if (name === 'actions') {
            return (
              <WorkSearchCellConnector
                key={name}
                workId={id}
                researcherId={researcher.id}
                workTitle={title}
                researcherName={researcher.researcherName}
                workEntity={workEntities.WANTED_CUTOFF_UNMET}
                showOpenResearcherButton={true}
              />
            );
          }

          return null;
        })
      }
    </TableRow>
  );
}

CutoffUnmetRow.propTypes = {
  id: PropTypes.number.isRequired,
  workFileId: PropTypes.number,
  researcher: PropTypes.object.isRequired,
  releaseDate: PropTypes.string.isRequired,
  titleSlug: PropTypes.string.isRequired,
  title: PropTypes.string.isRequired,
  lastSearchTime: PropTypes.string,
  disambiguation: PropTypes.string,
  isSelected: PropTypes.bool,
  columns: PropTypes.arrayOf(PropTypes.object).isRequired,
  onSelectedChange: PropTypes.func.isRequired
};

export default CutoffUnmetRow;
