
const { RawSource } = require("webpack").sources;

exports.CSSPresencePlugin = class CSSPresencePlugin {
    apply(compiler) {
        compiler.hooks.compilation.tap(
            "CSSPresencePlugin",
            (compilation) => {
                compilation.hooks.processAssets.tap(
                    {
                        name: "CSSPresencePlugin",
                        stage: compiler.webpack.Compilation.PROCESS_ASSETS_STAGE_ADDITIONS,
                    },
                    () => {
                        const hasCSS = Object.keys(compilation.assets).some(
                            (asset) => asset.endsWith(".css")
                        );

                        for (const chunk of compilation.chunks) {
                            for (const file of chunk.files) {
                                if (!file.endsWith(".mjs")) {
                                    continue;
                                }

                                const asset = compilation.getAsset(file);

                                if (!asset) {
                                    continue;
                                }

                                const source = String(asset.source.source());

                                if (source.includes("const hasCSS =")) {
                                    continue;
                                }

                                const updatedSource = source.replace(
                                    /\bexport\s*\{/,
                                    `const hasCSS = ${hasCSS}; export { hasCSS, `
                                );

                                if (updatedSource === source) {
                                    compilation.errors.push(
                                        new Error(
                                            `CSSPresencePlugin could not find an export declaration in ${file}.`
                                        )
                                    );
                                    continue;
                                }

                                compilation.updateAsset(
                                    file,
                                    new RawSource(updatedSource)
                                );
                            }
                        }
                    }
                );
            }
        );
    }
};
