import _ from 'lodash';
import PropTypes from 'prop-types';
import React, { Component } from 'react';
import FormInputGroup from 'Components/Form/FormInputGroup';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableRow from 'Components/Table/TableRow';
import { inputTypes } from 'Helpers/Props';
import titleCase from 'Utilities/String/titleCase';

class SelectVersionRow extends Component {

  //
  // Listeners

  onInputChange = ({ name, value }) => {
    this.props.onVersionSelect(parseInt(name), value);
  };

  //
  // Render

  render() {
    const {
      id,
      matchedVersionId,
      title,
      disambiguation,
      versions,
      columns
    } = this.props;

    const extendedTitle = disambiguation ? `${title} (${disambiguation})` : title;

    const values = _.map(versions, (workVersion) => {

      let value = `${workVersion.title}`;

      if (workVersion.disambiguation) {
        value = `${value} (${titleCase(workVersion.disambiguation)})`;
      }

      const extras = [];
      if (workVersion.language) {
        extras.push(workVersion.language);
      }
      if (workVersion.publisher) {
        extras.push(workVersion.publisher);
      }
      if (workVersion.isbn13) {
        extras.push(workVersion.isbn13);
      }
      if (workVersion.asin) {
        extras.push(workVersion.asin);
      }
      if (workVersion.format) {
        extras.push(workVersion.format);
      }
      if (workVersion.pageCount > 0) {
        extras.push(`${workVersion.pageCount}p`);
      }

      if (extras) {
        value = `${value} [${extras.join(', ')}]`;
      }

      return {
        key: workVersion.foreignVersionId,
        value
      };
    });

    const sortedValues = _.orderBy(values, ['value']);

    return (
      <TableRow>
        {
          columns.map((column) => {
            const {
              name,
              isVisible
            } = column;

            if (!isVisible) {
              return null;
            }

            if (name === 'work') {
              return (
                <TableRowCell key={name}>
                  {extendedTitle}
                </TableRowCell>
              );
            }

            if (name === 'version') {
              return (
                <TableRowCell key={name}>
                  <FormInputGroup
                    type={inputTypes.SELECT}
                    name={id.toString()}
                    values={sortedValues}
                    value={matchedVersionId}
                    onChange={this.onInputChange}
                  />
                </TableRowCell>
              );
            }

            return null;
          })
        }
      </TableRow>

    );
  }
}

SelectVersionRow.propTypes = {
  id: PropTypes.number.isRequired,
  matchedVersionId: PropTypes.string.isRequired,
  title: PropTypes.string.isRequired,
  disambiguation: PropTypes.string,
  versions: PropTypes.arrayOf(PropTypes.object).isRequired,
  onVersionSelect: PropTypes.func.isRequired,
  columns: PropTypes.arrayOf(PropTypes.object).isRequired
};

export default SelectVersionRow;
