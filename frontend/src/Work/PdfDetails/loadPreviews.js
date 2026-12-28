import createAjaxRequest from 'Utilities/createAjaxRequest';

// Reading a PDF takes a moment, so a long list is asked for in parts and shown as it comes in
export const PART_SIZE = 10;

export default function loadPreviews(workIds, fillGapsOnly, onPart) {
  let abort = null;
  let isStopped = false;

  const promise = (async() => {
    for (let i = 0; i < workIds.length; i += PART_SIZE) {
      const { request, abortRequest } = createAjaxRequest({
        url: '/work/pdfdetails/preview',
        method: 'POST',
        contentType: 'application/json',
        dataType: 'json',
        data: JSON.stringify({ workIds: workIds.slice(i, i + PART_SIZE), fillGapsOnly })
      });

      abort = abortRequest;

      const items = await request;

      if (isStopped) {
        return;
      }

      onPart(items, Math.min(i + PART_SIZE, workIds.length));
    }
  })().catch((error) => {
    if (!isStopped) {
      throw error;
    }
  });

  return {
    promise,
    stop: () => {
      isStopped = true;

      if (abort) {
        abort();
      }
    }
  };
}
