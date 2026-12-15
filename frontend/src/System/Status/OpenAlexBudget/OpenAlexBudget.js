import moment from 'moment';
import PropTypes from 'prop-types';
import React from 'react';
import DescriptionList from 'Components/DescriptionList/DescriptionList';
import DescriptionListItem from 'Components/DescriptionList/DescriptionListItem';
import FieldSet from 'Components/FieldSet';
import Link from 'Components/Link/Link';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import formatTime from 'Utilities/Date/formatTime';
import translate from 'Utilities/String/translate';

function dollars(value) {
  return `$${value.toFixed(2)}`;
}

function freeText(budget, timeFormat) {
  if (budget.freeRemainingUsd == null) {
    return translate('OpenAlexBudgetUnknown');
  }

  const left = budget.freeLimitUsd == null ?
    translate('OpenAlexBudgetFreeLeft', { remaining: dollars(budget.freeRemainingUsd) }) :
    translate('OpenAlexBudgetFreeLeftOfLimit', {
      remaining: dollars(budget.freeRemainingUsd),
      limit: dollars(budget.freeLimitUsd)
    });

  if (!budget.resetsAt) {
    return left;
  }

  return `${left} ${translate('OpenAlexBudgetResetsAt', {
    time: formatTime(budget.resetsAt, timeFormat),
    relative: moment(budget.resetsAt).fromNow()
  })}`;
}

function prepaidText(budget) {
  const spent = translate('OpenAlexBudgetPrepaidSpent', {
    spent: dollars(budget.prepaidSpentTodayUsd),
    cap: dollars(budget.prepaidCapUsd)
  });

  if (budget.prepaidRemainingUsd == null) {
    return spent;
  }

  return `${translate('OpenAlexBudgetPrepaidLeft', { remaining: dollars(budget.prepaidRemainingUsd) })} ${spent}`;
}

function stateText(budget, timeFormat) {
  const time = budget.resetsAt ? formatTime(budget.resetsAt, timeFormat) : null;

  if (budget.metadataPaused) {
    return time ?
      translate('OpenAlexBudgetStateMetadataPausedUntil', { time }) :
      translate('OpenAlexBudgetStateMetadataPaused');
  }

  if (budget.cachedPdfsStopped) {
    return time ?
      translate('OpenAlexBudgetStateCachedPdfsStoppedUntil', { time }) :
      translate('OpenAlexBudgetStateCachedPdfsStopped');
  }

  return translate('OpenAlexBudgetStateNormal');
}

function OpenAlexBudget(props) {
  const {
    isFetching,
    isPopulated,
    budget,
    timeFormat
  } = props;

  return (
    <FieldSet legend={translate('OpenAlexBudget')}>
      {
        isFetching && !isPopulated &&
          <LoadingIndicator />
      }

      {
        isPopulated && !budget.hasKey &&
          <div>
            {translate('OpenAlexBudgetNoKey')}{' '}
            <Link to="/settings/metadata">{translate('OpenAlexBudgetNoKeyLink')}</Link>
          </div>
      }

      {
        isPopulated && budget.hasKey &&
          <DescriptionList>
            <DescriptionListItem
              title={translate('OpenAlexBudgetState')}
              data={stateText(budget, timeFormat)}
            />

            <DescriptionListItem
              title={translate('OpenAlexBudgetFree')}
              data={freeText(budget, timeFormat)}
            />

            <DescriptionListItem
              title={translate('OpenAlexBudgetPrepaidTitle')}
              data={prepaidText(budget)}
            />

            <DescriptionListItem
              title={translate('OpenAlexBudgetCachedPdfsToday')}
              data={budget.cachedPdfsToday.toLocaleString()}
            />
          </DescriptionList>
      }
    </FieldSet>
  );
}

OpenAlexBudget.propTypes = {
  isFetching: PropTypes.bool.isRequired,
  isPopulated: PropTypes.bool.isRequired,
  budget: PropTypes.object.isRequired,
  timeFormat: PropTypes.string.isRequired
};

export default OpenAlexBudget;
