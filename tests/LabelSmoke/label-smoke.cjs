const {JSDOM} = require('jsdom');
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');

(async () => {
    const dom = new JSDOM('<html><body></body></html>', {runScripts: 'outside-only'});
    const {window} = dom;
    const {document} = window;
    const create = items => items.map((item, i) => '<div class="card" data-index="' + i + '" data-id="' + item.Id + '"><div class="cardBox"><div class="cardScalable"><a href="/details?id=' + item.Id + '">Artwork</a></div><div class="cardText">' + item.Name + '</div></div></div>').join('');
    // Load exactly as the injected script does, before HSS creates its row.
    window.eval(fs.readFileSync(path.resolve(__dirname, '../../src/Jellyfin.Plugin.Discovery/Web/discovery-labels.js'), 'utf8'));
    document.body.innerHTML = '<div class="b67c311e-93f1-4edd-a878-e2cc9c76924d"><div class="itemsContainer"></div></div><div class="unrelated"><div class="itemsContainer"></div></div>';
    document.querySelectorAll('.itemsContainer').forEach(c => c.getItemsHtml = create);
    await new Promise(r => setTimeout(r, 20));
    const items = [
        {Id:'a', Name:'Film', Taglines:['MoooDiscoveryLibrary:Movies']},
        {Id:'a', Name:'Film', Taglines:['MoooDiscoveryLibrary:Christmas Movies']},
        {Id:'b', Name:'Artist', Taglines:['MoooDiscoveryLibrary:Music <script>test</script>']},
        {Id:'c', Name:'Unlabelled', Taglines:['Existing tagline']}
    ];
    const row = document.querySelector('.b67c311e-93f1-4edd-a878-e2cc9c76924d .itemsContainer');
    const unrelated = document.querySelector('.unrelated .itemsContainer');
    row.innerHTML = row.getItemsHtml(items);
    unrelated.innerHTML = unrelated.getItemsHtml(items);
    assert.deepEqual([...row.querySelectorAll('.mooo-discovery-library-label')].map(x=>x.textContent), ['Movies','Christmas Movies','Music <script>test</script>']);
    assert.equal(row.querySelector('.cardBox').firstElementChild.className, 'mooo-discovery-library-label');
    assert.equal(row.querySelector('.cardText').textContent, 'Film');
    assert.equal(row.querySelector('a').getAttribute('href'), '/details?id=a');
    assert.equal(unrelated.querySelectorAll('.mooo-discovery-library-label').length, 0);
    assert.equal(row.querySelectorAll('script').length, 0);
    const replacement = document.createElement('div');
    replacement.className = 'itemsContainer';
    replacement.getItemsHtml = create;
    row.replaceWith(replacement);
    await new Promise(r=>setTimeout(r,20));
    replacement.innerHTML = replacement.getItemsHtml(items);
    assert.equal(replacement.querySelectorAll('.mooo-discovery-library-label').length, 3);
    dom.window.close();
    console.log('PASS: labels above thumbnail, exact library names, duplicate IDs, intact title/link, scoped rendering, safe text, re-created containers.');
})().catch(e=>{console.error(e);process.exitCode=1;});
