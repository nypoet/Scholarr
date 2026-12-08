import React, { Component } from 'react';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import SettingsToolbarConnector from 'Settings/SettingsToolbarConnector';
import translate from 'Utilities/String/translate';
// import MetadatasConnector from './Metadata/MetadatasConnector';
import MetadataProviderConnector from './MetadataProvider/MetadataProviderConnector';
import MetadataSourceConnector from './MetadataSource/MetadataSourceConnector';

// Each section saves through its own API; the toolbar's Save saves every section with changes
const SECTIONS = ['metadataSource', 'metadataProvider'];

class MetadataSettings extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this._saveCallbacks = {};

    this.state = {
      sections: {}
    };
  }

  //
  // Listeners

  setSectionState(section, payload) {
    this.setState((state) => ({
      sections: { ...state.sections, [section]: payload }
    }));
  }

  onSourceMounted = (saveCallback) => {
    this._saveCallbacks.metadataSource = saveCallback;
  };

  onSourceStateChange = (payload) => {
    this.setSectionState('metadataSource', payload);
  };

  onProviderMounted = (saveCallback) => {
    this._saveCallbacks.metadataProvider = saveCallback;
  };

  onProviderStateChange = (payload) => {
    this.setSectionState('metadataProvider', payload);
  };

  onSavePress = () => {
    const { sections } = this.state;
    const changed = SECTIONS.filter((section) => sections[section]?.hasPendingChanges);

    (changed.length ? changed : SECTIONS).forEach((section) => {
      const saveCallback = this._saveCallbacks[section];

      if (saveCallback) {
        saveCallback();
      }
    });
  };

  //
  // Render
  render() {
    const states = Object.values(this.state.sections);
    const isSaving = states.some((state) => state.isSaving);
    const hasPendingChanges = states.some((state) => state.hasPendingChanges);

    return (
      <PageContent title={translate('MetadataSettings')}>
        <SettingsToolbarConnector
          isSaving={isSaving}
          hasPendingChanges={hasPendingChanges}
          onSavePress={this.onSavePress}
        />

        <PageContentBody>
          <MetadataSourceConnector
            onChildMounted={this.onSourceMounted}
            onChildStateChange={this.onSourceStateChange}
          />

          <MetadataProviderConnector
            onChildMounted={this.onProviderMounted}
            onChildStateChange={this.onProviderStateChange}
          />
          {/* <MetadatasConnector /> */}
        </PageContentBody>
      </PageContent>
    );
  }
}

export default MetadataSettings;
