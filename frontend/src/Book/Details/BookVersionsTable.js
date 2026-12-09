import PropTypes from 'prop-types';
import React from 'react';
import { useSelector } from 'react-redux';
import Label from 'Components/Label';
import Link from 'Components/Link/Link';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import TableRow from 'Components/Table/TableRow';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import { sortVersions, versionTypeKey } from './versionRows';
import styles from './BookVersionsTable.css';

const columns = [
  { name: 'versionType', label: () => translate('Type'), isVisible: true },
  { name: 'publisher', label: () => translate('VersionHost'), isVisible: true },
  { name: 'arxivVersion', label: 'arXiv', isVisible: true },
  { name: 'license', label: () => translate('VersionLicense'), isVisible: true },
  { name: 'isOpenAccess', label: () => translate('VersionAccess'), isVisible: true },
  { name: 'links', label: () => translate('Links'), isVisible: true }
];

// Every copy of the work (#62): which version it is, where it is, and whether it is free to read
function BookVersionsTable({ bookId }) {
  const versions = sortVersions(useSelector((state) => state.editions.items), bookId);

  if (!versions.length) {
    return (
      <div className={styles.empty}>
        {translate('NoVersionsFound')}
      </div>
    );
  }

  return (
    <Table columns={columns}>
      <TableBody>
        {
          versions.map((version) => {
            const landingPage = version.links && version.links.length ? version.links[0].url : null;

            return (
              <TableRow key={version.id}>
                <TableRowCell>
                  {translate(versionTypeKey(version.versionType))}
                  {
                    version.monitored ?
                      <Label className={styles.monitored} kind={kinds.INFO}>
                        {translate('Monitored')}
                      </Label> :
                      null
                  }
                </TableRowCell>

                <TableRowCell>
                  {version.publisher}
                </TableRowCell>

                <TableRowCell>
                  {version.arxivVersion ? `v${version.arxivVersion}` : null}
                </TableRowCell>

                <TableRowCell>
                  {version.license}
                </TableRowCell>

                <TableRowCell>
                  <Label kind={version.isOpenAccess ? kinds.SUCCESS : kinds.DEFAULT}>
                    {translate(version.isOpenAccess ? 'VersionOpen' : 'VersionClosed')}
                  </Label>
                </TableRowCell>

                <TableRowCell className={styles.links}>
                  {
                    landingPage ?
                      <Link className={styles.link} to={landingPage}>
                        {translate('VersionLandingPage')}
                      </Link> :
                      null
                  }
                  {
                    version.pdfUrl ?
                      <Link className={styles.link} to={version.pdfUrl}>
                        PDF
                      </Link> :
                      null
                  }
                </TableRowCell>
              </TableRow>
            );
          })
        }
      </TableBody>
    </Table>
  );
}

BookVersionsTable.propTypes = {
  bookId: PropTypes.number.isRequired
};

export default BookVersionsTable;
