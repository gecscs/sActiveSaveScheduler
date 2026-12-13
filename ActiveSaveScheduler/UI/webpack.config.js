
const path = require("path");
const webpack = require("webpack");
const MOD = require("./mod.json");
const MiniCssExtractPlugin = require("mini-css-extract-plugin");
const TerserPlugin = require("terser-webpack-plugin");
const sass = require("sass");
const { CSSPresencePlugin } = require("./tools/css-presence");

const userDataPath = process.env.CSII_USERDATAPATH;

if (!userDataPath) {
    throw new Error(
        "CSII_USERDATAPATH is not set. Install/configure the Cities: Skylines II modding toolchain first."
    );
}

const moduleMetadata = [
    "Cities: Skylines II UI Module",
    `Id: ${MOD.id}`,
    `Author: ${MOD.author}`,
    `Version: ${MOD.version}`,
    "Dependencies:"
].join("\n * ");

class UIModuleMetadataPlugin {
    apply(compiler) {
        compiler.hooks.compilation.tap(
            "UIModuleMetadataPlugin",
            (compilation) => {
                compilation.hooks.processAssets.tap(
                    {
                        name: "UIModuleMetadataPlugin",
                        stage: compiler.webpack.Compilation.PROCESS_ASSETS_STAGE_REPORT
                    },
                    () => {
                        const filename = `${MOD.id}.mjs`;
                        const asset = compilation.getAsset(filename);

                        if (!asset) {
                            compilation.errors.push(
                                new Error(`UI module output not found: ${filename}`)
                            );
                            return;
                        }

                        const metadata = [
                            "/*",
                            " * Cities: Skylines II UI Module",
                            ` * Id: ${MOD.id}`,
                            ` * Author: ${MOD.author}`,
                            ` * Version: ${MOD.version}`,
                            " * Dependencies:",
                            " */",
                            ""
                        ].join("\n");

                        compilation.updateAsset(
                            filename,
                            new webpack.sources.RawSource(
                                metadata + asset.source.source()
                            )
                        );
                    }
                );
            }
        );
    }
}


module.exports = {
    mode: "production",
    stats: "errors-warnings",

    entry: {
        [MOD.id]: "./src/index.tsx"
    },

    externalsType: "window",

    externals: {
        react: "React",
        "react-dom": "ReactDOM",
        "cs2/modding": "cs2/modding",
        "cs2/api": "cs2/api",
        "cs2/bindings": "cs2/bindings",
        "cs2/l10n": "cs2/l10n",
        "cs2/ui": "cs2/ui",
        "cs2/input": "cs2/input",
        "cs2/utils": "cs2/utils",
        "cohtml/cohtml": "cohtml/cohtml"
    },

    module: {
        rules: [
            {
                test: /\.tsx?$/,
                use: "ts-loader",
                exclude: /node_modules/
            },
            {
                test: /\.s?css$/,
                include: path.join(__dirname, "src"),
                use: [
                    MiniCssExtractPlugin.loader,
                    {
                        loader: "css-loader",
                        options: {
                            url: true,
                            importLoaders: 1,
                            modules: {
                                auto: true,
                                namedExport: true,
                                exportLocalsConvention: "camelCase",
                                localIdentName: "[local]_[hash:base64:3]"
                            }
                        }
                    },
                    {
                        loader: "sass-loader",
                        options: {
                            implementation: sass,
                            api: "modern"
                        }
                    }
                ]
            },
            {
                test: /\.(png|jpe?g|gif|svg)$/i,
                type: "asset/resource",
                generator: {
                    filename: "images/[name][ext][query]"
                }
            }
        ]
    },

    resolve: {
        extensions: [".tsx", ".ts", ".js"],
        modules: ["node_modules", path.join(__dirname, "src")],
        alias: {
            "mod.json": path.resolve(__dirname, "mod.json")
        }
    },

    output: {
        path: path.resolve(userDataPath, "Mods", MOD.id),
        filename: "[name].mjs",
        library: {
            type: "module"
        },
        publicPath: "coui://ui-mods/"
    },

    optimization: {
        minimize: true,
        minimizer: [
            new TerserPlugin()
        ]
    },

    experiments: {
        outputModule: true
    },

    plugins: [
        new MiniCssExtractPlugin(),
        new CSSPresencePlugin(),
        new UIModuleMetadataPlugin()
    ]
};
