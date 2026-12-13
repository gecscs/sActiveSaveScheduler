const path = require("path");
const MOD = require("./mod.json");
const MiniCssExtractPlugin = require("mini-css-extract-plugin");
const TerserPlugin = require("terser-webpack-plugin");
const sass = require("sass");

const userDataPath = process.env.CSII_USERDATAPATH;
if (!userDataPath) {
  throw new Error("CSII_USERDATAPATH is not set. Install/configure the Cities: Skylines II modding toolchain first.");
}

module.exports = {
  mode: "production",
  stats: "errors-warnings",
  entry: { [MOD.id]: "./src/index.tsx" },
  externalsType: "window",
  externals: {
    react: "React",
    "react-dom": "ReactDOM",
    "cs2/modding": "cs2/modding",
    "cs2/api": "cs2/api",
    "cs2/ui": "cs2/ui",
    "cs2/l10n": "cs2/l10n"
  },
  module: {
    rules: [
      { test: /\.tsx?$/, use: "ts-loader", exclude: /node_modules/ },
      {
        test: /\.s?css$/,
        include: path.join(__dirname, "src"),
        use: [MiniCssExtractPlugin.loader,
          { loader: "css-loader", options: { modules: { auto: true, exportLocalsConvention: "camelCase" } } },
          { loader: "sass-loader", options: { implementation: sass, api: "modern" } }
        ]
      },
      { test: /\.svg$/i, type: "asset/resource", generator: { filename: "images/[name][ext]" } }
    ]
  },
  resolve: { extensions: [".tsx", ".ts", ".js"] },
  output: {
    path: path.resolve(userDataPath, "Mods", MOD.id),
    filename: "[name].js",
    library: { type: "module" },
    publicPath: "coui://ui-mods/"
  },
  optimization: { minimize: true, minimizer: [new TerserPlugin()] },
  experiments: { outputModule: true },
  plugins: [new MiniCssExtractPlugin()]
};
