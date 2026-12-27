import PropTypes from 'prop-types';
import React, { Component } from 'react';
import Alert from 'Components/Alert';
import Button from 'Components/Link/Button';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import { scrollDirections } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import SelectVersionRowConnector from './SelectVersionRowConnector';
import styles from './SelectVersionModalContent.css';

const columns = [
  {
    name: 'work',
    label: () => translate('Book'),
    isVisible: true
  },
  {
    name: 'version',
    label: () => translate('Edition'),
    isVisible: true
  }
];

class SelectVersionModalContent extends Component {

  //
  // Render

  render() {
    const {
      works,
      isPopulated,
      isFetching,
      error,
      onVersionSelect,
      onModalClose,
      ...otherProps
    } = this.props;

    if (!isPopulated && !error) {
      return (<LoadingIndicator />);
    }

    if (!isFetching && error) {
      return (
        <div>
          {translate('LoadingEditionsFailed')}
        </div>
      );
    }

    return (
      <ModalContent onModalClose={onModalClose}>
        <ModalHeader>
          {translate('ManualImportSelectEdition')}
        </ModalHeader>

        <ModalBody
          className={styles.modalBody}
          scrollDirection={scrollDirections.VERTICAL}
        >
          <Alert>
            Overrriding an version here will <b>disable automatic version selection</b> for that work in future.
          </Alert>

          <Table
            columns={columns}
            {...otherProps}
          >
            <TableBody>
              {
                works.map((item) => {
                  return (
                    <SelectVersionRowConnector
                      key={item.work.id}
                      matchedVersionId={item.matchedVersionId}
                      columns={columns}
                      onVersionSelect={onVersionSelect}
                      {...item.work}
                    />
                  );
                })
              }
            </TableBody>
          </Table>
        </ModalBody>

        <ModalFooter>
          <Button onPress={onModalClose}>
            {translate('Cancel')}
          </Button>
        </ModalFooter>
      </ModalContent>
    );
  }
}

SelectVersionModalContent.propTypes = {
  works: PropTypes.arrayOf(PropTypes.object).isRequired,
  isFetching: PropTypes.bool,
  isPopulated: PropTypes.bool,
  error: PropTypes.object,
  onVersionSelect: PropTypes.func.isRequired,
  onModalClose: PropTypes.func.isRequired
};

export default SelectVersionModalContent;
