ModalManager.prototype.open = function (args) {
    var self = this;
    var $modal = $('#' + this._modalId);
    var $modalContent = $modal.find('.modal-content');

    $.ajax({
        url: self.options.viewUrl,
        type: 'GET',
        data: args,
        success: function (html) {
            $modalContent.html(html);

            var externalSrcs = [];
            var inlineScripts = [];

            $modalContent.find('script').each(function () {
                var src = $(this).attr('src');
                if (src) {
                    externalSrcs.push(src.split('?')[0]); 
                } else {
                    inlineScripts.push($(this).text());
                }
                $(this).remove();
            });

            function runInlineScripts() {
                inlineScripts.forEach(function (code) {
                    try { eval(code); } catch (e) { console.error('Modal inline script error:', e); }
                });
                $modal.modal('show');
                self._bindFormSubmit($modal, $modalContent);
            }

            if (externalSrcs.length === 0) {
                runInlineScripts();
                return;
            }

            var loaded = 0;
            externalSrcs.forEach(function (src) {
                $('body script[src^="' + src + '"]').remove();

                var script = document.createElement('script');
                script.src = src + '?v=' + Date.now();
                script.onload = function () {
                    loaded++;
                    if (loaded === externalSrcs.length) runInlineScripts();
                };
                script.onerror = function () {
                    loaded++;
                    if (loaded === externalSrcs.length) runInlineScripts();
                };
                document.body.appendChild(script);
            });
        },
        error: function () {
            alert('Error... Please try again.');
        }
    });
};