import moment from 'moment';
import PropTypes from 'prop-types';
import React from 'react';
import Alert from 'Components/Alert';
import FieldSet from 'Components/FieldSet';
import Form from 'Components/Form/Form';
import FormGroup from 'Components/Form/FormGroup';
import FormInputGroup from 'Components/Form/FormInputGroup';
import FormLabel from 'Components/Form/FormLabel';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import { inputTypes, kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './MetadataSource.css';

function budgetText(budget) {
  if (!budget || budget.remaining == null) {
    return translate('OpenAlexBudgetUnknown');
  }

  const remaining = budget.remaining.toLocaleString();

  const text = budget.limit == null ?
    translate('OpenAlexBudgetRemaining', { remaining }) :
    translate('OpenAlexBudgetRemainingOfLimit', { remaining, limit: budget.limit.toLocaleString() });

  const parts = [text];

  if (budget.resetsAt) {
    parts.push(translate('OpenAlexBudgetResets', { time: moment(budget.resetsAt).fromNow() }));
  }

  if (budget.prepaidRemainingUsd != null) {
    parts.push(translate('OpenAlexBudgetPrepaid', {
      remaining: budget.prepaidRemainingUsd.toFixed(2),
      spent: budget.prepaidSpentTodayUsd.toFixed(2),
      cap: budget.prepaidCapUsd.toFixed(2)
    }));
  }

  return parts.join(' ');
}

function MetadataSource(props) {
  const {
    isFetching,
    error,
    settings,
    hasSettings,
    onInputChange
  } = props;

  return (
    <div>
      {
        isFetching &&
          <LoadingIndicator />
      }

      {
        !isFetching && error &&
          <Alert kind={kinds.DANGER}>
            {translate('UnableToLoadMetadataSourceSettings')}
          </Alert>
      }

      {
        hasSettings && !isFetching && !error &&
          <Form>
            <FieldSet legend={translate('MetadataSources')}>
              <FormGroup>
                <FormLabel>{translate('OpenAlexApiKey')}</FormLabel>

                <FormInputGroup
                  type={inputTypes.PASSWORD}
                  name="openAlexApiKey"
                  helpText={translate('OpenAlexApiKeyHelpText')}
                  helpTextWarning={settings.openAlexApiKey.value ? undefined : translate('OpenAlexApiKeyMissing')}
                  onChange={onInputChange}
                  {...settings.openAlexApiKey}
                />
              </FormGroup>

              <FormGroup>
                <FormLabel>{translate('MetadataContactEmail')}</FormLabel>

                <FormInputGroup
                  type={inputTypes.TEXT}
                  name="metadataContactEmail"
                  helpText={translate('MetadataContactEmailHelpText')}
                  helpTextWarning={settings.metadataContactEmail.value ? undefined : translate('MetadataContactEmailMissing')}
                  onChange={onInputChange}
                  {...settings.metadataContactEmail}
                />
              </FormGroup>

              <FormGroup>
                <FormLabel>{translate('OpenAlexPrepaidCap')}</FormLabel>

                <FormInputGroup
                  type={inputTypes.NUMBER}
                  name="openAlexPrepaidCapUsd"
                  min={0}
                  step={0.01}
                  isFloat={true}
                  helpText={translate('OpenAlexPrepaidCapHelpText')}
                  onChange={onInputChange}
                  {...settings.openAlexPrepaidCapUsd}
                />
              </FormGroup>

              <FormGroup>
                <FormLabel>{translate('OpenAlexBudget')}</FormLabel>

                <div className={styles.value}>
                  {budgetText(settings.openAlexBudget.value)}
                </div>
              </FormGroup>

              <FormGroup>
                <FormLabel>{translate('WileyTdmToken')}</FormLabel>

                <FormInputGroup
                  type={inputTypes.PASSWORD}
                  name="wileyTdmToken"
                  helpText={translate('WileyTdmTokenHelpText')}
                  onChange={onInputChange}
                  {...settings.wileyTdmToken}
                />
              </FormGroup>

              <FormGroup>
                <FormLabel>{translate('WileyTdmClosedAccess')}</FormLabel>

                <FormInputGroup
                  type={inputTypes.CHECK}
                  name="wileyTdmClosedAccess"
                  helpText={translate('WileyTdmClosedAccessHelpText')}
                  onChange={onInputChange}
                  {...settings.wileyTdmClosedAccess}
                />
              </FormGroup>

              <FormGroup>
                <FormLabel>{translate('MetadataProviderOrder')}</FormLabel>

                <div className={styles.value}>
                  {translate('MetadataProviderOrderText')}
                </div>
              </FormGroup>
            </FieldSet>
          </Form>
      }
    </div>
  );
}

MetadataSource.propTypes = {
  isFetching: PropTypes.bool.isRequired,
  error: PropTypes.object,
  settings: PropTypes.object.isRequired,
  hasSettings: PropTypes.bool.isRequired,
  onInputChange: PropTypes.func.isRequired
};

export default MetadataSource;
