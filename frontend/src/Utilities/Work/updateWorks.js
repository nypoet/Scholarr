import _ from 'lodash';
import { update } from 'Store/Actions/baseActions';

function updateWorks(section, works, workIds, options) {
  const data = _.reduce(works, (result, item) => {
    if (workIds.indexOf(item.id) > -1) {
      result.push({
        ...item,
        ...options
      });
    } else {
      result.push(item);
    }

    return result;
  }, []);

  return update({ section, data });
}

export default updateWorks;
