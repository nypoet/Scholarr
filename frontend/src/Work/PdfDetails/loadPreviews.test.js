import { beforeEach, describe, expect, it, jest } from '@jest/globals';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import loadPreviews from './loadPreviews';

jest.mock('Utilities/createAjaxRequest', () => jest.fn());

const ids = Array.from({ length: 23 }, (_, i) => i + 1);

describe('loadPreviews', () => {
  beforeEach(() => {
    createAjaxRequest.mockReset();
  });

  it('asks in parts and passes each on', async() => {
    createAjaxRequest.mockImplementation(({ data }) => ({ request: Promise.resolve(JSON.parse(data).workIds), abortRequest: jest.fn() }));
    const parts = [];

    await loadPreviews(ids, { fillGapsOnly: true }, (items, checked) => parts.push([items.length, checked])).promise;

    expect(parts).toEqual([[10, 10], [10, 20], [3, 23]]);
    expect(JSON.parse(createAjaxRequest.mock.calls[2][0].data)).toEqual({ workIds: [21, 22, 23], fillGapsOnly: true });
  });

  it('stops without an error when the window closes', async() => {
    const abortRequest = jest.fn();
    let fail = null;
    createAjaxRequest.mockReturnValue({ request: new Promise((_, reject) => {
      fail = reject;
    }), abortRequest });
    const onPart = jest.fn();
    const { promise, stop } = loadPreviews(ids, {}, onPart);

    stop();
    fail({ aborted: true });
    await promise;

    expect(abortRequest).toHaveBeenCalled();
    expect(createAjaxRequest).toHaveBeenCalledTimes(1);
    expect(onPart).not.toHaveBeenCalled();
  });

  it('passes on an error', async() => {
    createAjaxRequest.mockReturnValue({ request: Promise.reject(new Error('500')), abortRequest: jest.fn() });

    await expect(loadPreviews(ids, {}, jest.fn()).promise).rejects.toThrow('500');
  });
});
