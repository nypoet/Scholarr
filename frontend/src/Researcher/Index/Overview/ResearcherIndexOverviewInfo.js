import PropTypes from 'prop-types';
import React from 'react';
import { icons } from 'Helpers/Props';
import researcherStats, { researcherStatSwitches } from 'Researcher/researcherStats';
import dimensions from 'Styles/Variables/dimensions';
import formatDateTime from 'Utilities/Date/formatDateTime';
import getRelativeDate from 'Utilities/Date/getRelativeDate';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import ResearcherIndexOverviewInfoRow from './ResearcherIndexOverviewInfoRow';
import styles from './ResearcherIndexOverviewInfo.css';

const infoRowHeight = parseInt(dimensions.researcherIndexOverviewInfoRowHeight);

const rows = [
  {
    name: 'monitored',
    showProp: 'showMonitored',
    valueProp: 'monitored'

  },
  {
    name: 'qualityProfileId',
    showProp: 'showQualityProfile',
    valueProp: 'qualityProfileId'
  },
  {
    name: 'lastWork',
    showProp: 'showLastWork',
    valueProp: 'lastWork'
  },
  {
    name: 'added',
    showProp: 'showAdded',
    valueProp: 'added'
  },
  {
    name: 'workCount',
    showProp: 'showWorkCount',
    valueProp: 'workCount'
  },
  ...Object.entries(researcherStatSwitches).map(([name, showProp]) => ({
    name,
    showProp,
    valueProp: name
  })),
  {
    name: 'path',
    showProp: 'showPath',
    valueProp: 'path'
  },
  {
    name: 'sizeOnDisk',
    showProp: 'showSizeOnDisk',
    valueProp: 'sizeOnDisk'
  }
];

// The height that fits every line switched on, so none is left out without a word (#119)
export function getInfoHeight(options, sortKey) {
  const count = rows.filter(({ name, showProp }) => options[showProp] || sortKey === name).length;

  return (count + 1) * (infoRowHeight + 4);
}

function isVisible(row, props) {
  const {
    name,
    showProp,
    valueProp
  } = row;

  if (props[valueProp] == null) {
    return false;
  }

  return props[showProp] || props.sortKey === name;
}

function getInfoRowProps(row, props) {
  const { name } = row;

  if (name === 'monitored') {
    const monitoredText = props.monitored ? 'Monitored' : 'Unmonitored';

    return {
      title: monitoredText,
      iconName: props.monitored ? icons.MONITORED : icons.UNMONITORED,
      label: monitoredText
    };
  }

  if (name === 'qualityProfileId' && !!props.qualityProfile?.name) {
    return {
      title: translate('QualityProfile'),
      iconName: icons.PROFILE,
      label: props.qualityProfile.name
    };
  }

  if (name === 'lastWork') {
    const {
      lastWork,
      showRelativeDates,
      shortDateFormat,
      timeFormat
    } = props;

    return {
      title: translate('LastWorkTitle', { title: lastWork.title }),
      iconName: icons.CALENDAR,
      label: getRelativeDate(
        lastWork.releaseDate,
        shortDateFormat,
        showRelativeDates,
        {
          timeFormat,
          timeForToday: true
        }
      )
    };
  }

  if (name === 'added') {
    const {
      added,
      showRelativeDates,
      shortDateFormat,
      longDateFormat,
      timeFormat
    } = props;

    return {
      title: `Added: ${formatDateTime(added, longDateFormat, timeFormat)}`,
      iconName: icons.ADD,
      label: getRelativeDate(
        added,
        shortDateFormat,
        showRelativeDates,
        {
          timeFormat,
          timeForToday: true
        }
      )
    };
  }

  if (name === 'workCount') {
    const { workCount } = props;
    let works = translate('WorkCountOne');

    if (workCount === 0) {
      works = translate('WorkCountNone');
    } else if (workCount > 1) {
      works = translate('WorkCountMany', { count: workCount });
    }

    return {
      title: translate('WorkCount'),
      iconName: icons.WORK,
      label: works
    };
  }

  if (researcherStatSwitches[name]) {
    const [stat] = researcherStats(props, { [researcherStatSwitches[name]]: true });

    return stat && {
      title: name === 'disambiguation' ? stat.text : stat.hint,
      iconName: stat.icon,
      label: stat.text
    };
  }

  if (name === 'path') {
    return {
      title: props.path,
      iconName: icons.FOLDER,
      label: props.path
    };
  }

  if (name === 'sizeOnDisk') {
    return {
      title: 'Size on Disk',
      iconName: icons.DRIVE,
      label: formatBytes(props.sizeOnDisk)
    };
  }
}

function ResearcherIndexOverviewInfo(props) {
  const {
    height,
    nextAiring,
    showRelativeDates,
    shortDateFormat,
    longDateFormat,
    timeFormat
  } = props;

  let shownRows = 1;

  const maxRows = Math.floor(height / (infoRowHeight + 4));

  return (
    <div className={styles.infos}>
      {
        !!nextAiring &&
          <ResearcherIndexOverviewInfoRow
            title={formatDateTime(nextAiring, longDateFormat, timeFormat)}
            iconName={icons.SCHEDULED}
            label={getRelativeDate(
              nextAiring,
              shortDateFormat,
              showRelativeDates,
              {
                timeFormat,
                timeForToday: true
              }
            )}
          />
      }

      {
        rows.map((row) => {
          if (!isVisible(row, props)) {
            return null;
          }

          if (shownRows >= maxRows) {
            return null;
          }

          shownRows++;

          const infoRowProps = getInfoRowProps(row, props);

          return (
            <ResearcherIndexOverviewInfoRow
              key={row.name}
              {...infoRowProps}
            />
          );
        })
      }
    </div>
  );
}

ResearcherIndexOverviewInfo.propTypes = {
  height: PropTypes.number.isRequired,
  showMonitored: PropTypes.bool.isRequired,
  showQualityProfile: PropTypes.bool.isRequired,
  showAdded: PropTypes.bool.isRequired,
  showWorkCount: PropTypes.bool.isRequired,
  showPath: PropTypes.bool.isRequired,
  showSizeOnDisk: PropTypes.bool.isRequired,
  monitored: PropTypes.bool.isRequired,
  nextAiring: PropTypes.string,
  qualityProfile: PropTypes.object.isRequired,
  lastWork: PropTypes.object,
  added: PropTypes.string,
  workCount: PropTypes.number.isRequired,
  path: PropTypes.string.isRequired,
  sizeOnDisk: PropTypes.number,
  sortKey: PropTypes.string.isRequired,
  showRelativeDates: PropTypes.bool.isRequired,
  shortDateFormat: PropTypes.string.isRequired,
  longDateFormat: PropTypes.string.isRequired,
  timeFormat: PropTypes.string.isRequired
};

export default ResearcherIndexOverviewInfo;
